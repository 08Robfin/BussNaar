using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

sealed partial class Program
{
    static SolidColorBrush Paint(string hex) => new((Color)ColorConverter.ConvertFromString("#"+hex));
    Brush Ink => Paint(dark ? "F3F2F5" : "25242B");
    Brush Muted => Paint(dark ? "B7B5BF" : "65636D");
    Brush Ground => Paint(dark ? "1C1B21" : "F7F6F8");
    Brush Paper => Paint(dark ? "27262D" : "FFFFFF");
    Brush BorderLine => Paint(dark ? "494750" : "D8D6DE");
    Brush AccentBrush => BrushFor(accent.Fill);
    Brush AccentSurface => BrushFor(accent.Blend(dark ? System.Drawing.Color.FromArgb(35, 34, 41) : System.Drawing.Color.White, dark ? .13 : .27));
    Brush AccentOutline => dark ? AccentBrush : BrushFor(accent.Blend(System.Drawing.Color.FromArgb(34, 33, 39), .42));
    static readonly Brush Black = Paint("25242B");
    static SolidColorBrush BrushFor(System.Drawing.Color color) => new(Color.FromRgb(color.R, color.G, color.B));
    StackPanel body = new();
    CancellationTokenSource? lookup;
    Route? draft;
    Stop? stop;
    string search = "";
    bool startup;

    TextBlock Text(string value,double size=16,bool bold=false,Brush? color=null) => new() {
        Text=value,FontSize=size,FontWeight=bold ? FontWeights.Bold:FontWeights.Normal,
        Foreground=color ?? Ink,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,9)
    };
    static Border Card(UIElement child,Brush brush,int pad=18) => new() {
        Child=child,Background=brush,CornerRadius=new CornerRadius(16),
        Padding=new Thickness(pad),Margin=new Thickness(0,0,0,12)
    };
    Button Button(string label,Action click,bool primary=false,Brush? fill=null,bool compact=false,Brush? outline=null)
    {
        var content = Text(label,15,true,primary ? Black:Ink);
        content.Margin = new Thickness(0);
        var template = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetValue(Border.CornerRadiusProperty,new CornerRadius(12));
        border.SetValue(Border.PaddingProperty,compact ? new Thickness(10,8,10,8) : new Thickness(14,12,14,12));
        border.SetValue(Border.BackgroundProperty,fill ?? (primary ? AccentBrush:Paper));
        border.SetValue(Border.BorderThicknessProperty,new Thickness(1));
        border.SetValue(Border.BorderBrushProperty,outline ?? Brushes.Transparent);
        border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
        template.VisualTree = border;
        var b = new Button { Content=content,Template=template,Margin=new Thickness(0,0,0,10),
            Cursor=System.Windows.Input.Cursors.Hand };
        b.MouseEnter += (_,_) => b.Opacity=.78;
        b.MouseLeave += (_,_) => b.Opacity=1;
        b.Click += (_,_) => click();
        return b;
    }
    TextBox Input(string value)
    {
        var shell = new FrameworkElementFactory(typeof(Border), "Field");
        shell.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
        shell.SetValue(Border.PaddingProperty, new Thickness(13, 9, 13, 9));
        shell.SetValue(Border.BackgroundProperty, Paper);
        shell.SetValue(Border.BorderBrushProperty, BorderLine);
        shell.SetValue(Border.BorderThicknessProperty, new Thickness(1.5));
        shell.AppendChild(new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost"));
        var template = new ControlTemplate(typeof(TextBox)) { VisualTree = shell };
        template.Triggers.Add(new Trigger
        {
            Property = UIElement.IsKeyboardFocusWithinProperty,
            Value = true,
            Setters = { new Setter(Border.BorderBrushProperty, AccentOutline, "Field") }
        });
        return new TextBox
        {
            Text = value, FontSize = 18, Foreground = Ink, CaretBrush = Ink,
            MaxLength = 90, Margin = new Thickness(0, 0, 0, 14), Template = template
        };
    }

    CheckBox StartupSwitch()
    {
        var track = new FrameworkElementFactory(typeof(Border), "Track");
        track.SetValue(Border.WidthProperty, 44d);
        track.SetValue(Border.HeightProperty, 25d);
        track.SetValue(Border.CornerRadiusProperty, new CornerRadius(13));
        track.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        track.SetValue(Border.BorderBrushProperty, Muted);
        track.SetValue(Border.BackgroundProperty, Paper);
        track.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 9, 0));
        track.SetValue(DockPanel.DockProperty, Dock.Left);
        var thumb = new FrameworkElementFactory(typeof(Border), "Thumb");
        thumb.SetValue(Border.WidthProperty, 17d);
        thumb.SetValue(Border.HeightProperty, 17d);
        thumb.SetValue(Border.CornerRadiusProperty, new CornerRadius(9));
        thumb.SetValue(Border.BackgroundProperty, Muted);
        thumb.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 3, 0));
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
        thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        track.AppendChild(thumb);
        var panel = new FrameworkElementFactory(typeof(DockPanel));
        panel.AppendChild(track);
        var label = new FrameworkElementFactory(typeof(ContentPresenter));
        label.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        panel.AppendChild(label);
        var template = new ControlTemplate(typeof(CheckBox)) { VisualTree = panel };
        template.Triggers.Add(new Trigger
        {
            Property = System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty, Value = true,
            Setters =
            {
                new Setter(Border.BackgroundProperty, AccentBrush, "Track"),
                new Setter(Border.BackgroundProperty, Black, "Thumb"),
                new Setter(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right, "Thumb")
            }
        });
        var check = new CheckBox
        {
            Content = "Start med Windows", IsChecked = startup, Foreground = Ink,
            FontSize = 16, Margin = new Thickness(0, 0, 0, 14), Template = template,
            HorizontalAlignment = HorizontalAlignment.Left, Cursor = System.Windows.Input.Cursors.Hand
        };
        check.Click += (_, _) => startup = check.IsChecked == true;
        return check;
    }

    static Image TrayPreview(string number, bool night, AccentColor color, double size)
    {
        using var icon = DrawTrayIcon(number, night, color);
        using var stream = new System.IO.MemoryStream();
        icon.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
        stream.Position = 0;
        return new Image
        {
            Source = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad),
            Width = size, Height = size, Margin = new Thickness(0, 0, 7, 0)
        };
    }

    Border TrayGuide()
    {
        var instructions = new StackPanel();
        var heading = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
        heading.Children.Add(TrayPreview("4", dark, accent, 25));
        var title = Text("Vis tallet ved klokka", 16, true);
        title.Margin = new Thickness(0);
        title.VerticalAlignment = VerticalAlignment.Center;
        heading.Children.Add(title);
        instructions.Children.Add(heading);
        var steps = Text("1. Klikk på pilen opp ved Windows-klokka.\n2. Dra BussNår?-ikonet fra menyen og slipp det ved klokka.", 14, false, Muted);
        steps.Margin = new Thickness(0);
        instructions.Children.Add(steps);
        return Card(instructions, AccentSurface, 14);
    }
    static Image Bus(int size) => new() {
        Source=BitmapDecoder.Create(new Uri("pack://application:,,,/assets/bus.ico"), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.MaxBy(f=>f.PixelWidth),
        Width=size,Height=size,Stretch=Stretch.Uniform
    };

    Button ThemeChoice(bool night)
    {
        bool selected = dark == night;
        var b=Button("",()=>{ dark=night; Page(1); },fill:selected ? AccentSurface : Paper,outline:selected ? AccentOutline : null);
        var row=new DockPanel();
        var sample = TrayPreview("38", night, accent, 29);
        sample.Margin = new Thickness(4, 0, 0, 0);
        DockPanel.SetDock(sample,Dock.Right);
        row.Children.Add(sample);
        var label=Text(night ? "Mørkt":"Lyst",16,selected);
        label.Margin=new Thickness(0);
        label.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(label);
        b.Content=row;
        System.Windows.Automation.AutomationProperties.SetName(b, selected ? $"{label.Text}, valgt" : label.Text);
        return b;
    }

    UIElement AccentChoices()
    {
        var grid = new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 };
        foreach (var choice in AccentColor.Choices)
        {
            bool selected = choice == accent;
            var button = Button("", () => { accent = choice; Page(1); }, fill: selected ? AccentSurface : Paper,
                compact: true, outline: selected ? AccentOutline : null);
            button.Margin = new Thickness(0, 0, 6, 8);
            var row = new DockPanel();
            row.Children.Add(new Border {
                Width = 13, Height = 13, CornerRadius = new CornerRadius(7),
                Background = BrushFor(choice.Fill), Margin = new Thickness(0, 0, 7, 0)
            });
            var name = Text(choice.Name, 14, selected);
            name.Margin = new Thickness(0);
            name.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(name);
            button.Content = row;
            System.Windows.Automation.AutomationProperties.SetName(button, selected ? $"{choice.Name}, valgt" : choice.Name);
            grid.Children.Add(button);
        }
        return grid;
    }

    void Create(bool compact)
    {
        window?.Close();
        board = compact;
        var w = window = new Window {
            Title="BussNår?",Width=compact ? 400:634,Height=compact ? 565:616,
            MinWidth=compact ? 350:470,MinHeight=380,Background=Ground,
            FontFamily=new FontFamily("Segoe UI"),WindowStartupLocation=WindowStartupLocation.CenterScreen
        };
        w.Closed += (_,_) => {
            lookup?.Cancel();
            window = null;
            board = false;
            body = new();
            dark = saved.Dark ?? false;
            accent = AccentColor.Find(saved.Accent);
            if (saved.Route == null) Shutdown();
        };
    }

    void Setup()
    {
        if (window != null && !board) { window.Activate(); return; }
        Create(false);
        draft = saved.Route;
        stop = null;
        search = "";
        startup = StartupPath() != null;
        Page(saved.Dark == null ? 0:1);
        window!.Show();
    }

    void Page(int step)
    {
        lookup?.Cancel();
        var layout = new DockPanel { Margin = new Thickness(28, 17, 28, 0), MaxWidth = 580 };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 19) };
        DockPanel.SetDock(header, Dock.Top);
        var logo = Bus(32);
        logo.Margin = new Thickness(0, 0, 7, 0);
        header.Children.Add(logo);
        var progress = Text($"{step+1} av 5", 13, false, Muted);
        progress.Margin = new Thickness(0, 0, 1, 0);
        progress.VerticalAlignment = VerticalAlignment.Center;
        DockPanel.SetDock(progress, Dock.Right);
        header.Children.Add(progress);
        if (step > 0)
        {
            var back = Button("Tilbake", () => Page(step == 4 && stop == null ? 1 : step - 1),
                fill: Brushes.Transparent, compact: true);
            back.Margin = new Thickness(0, 0, 10, 0);
            DockPanel.SetDock(back, Dock.Right);
            header.Children.Add(back);
        }
        var brand = Text("BussNår?", 17, true);
        brand.Margin = new Thickness(0);
        brand.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(brand);
        layout.Children.Add(header);
        body = new StackPanel { Margin = new Thickness(0, 0, 5, 12) };
        layout.Children.Add(new ScrollViewer { Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
        window!.Background=Ground;
        window.Content=layout;
        void Add(UIElement e) => body.Children.Add(e);
        switch(step)
        {
            case 0:
                Add(Text("Når går bussen?",42,true));
                Add(Text("Se neste avgang ved Windows-klokka.",17,false,Muted));
                var demo = new StackPanel { Orientation = Orientation.Horizontal };
                demo.Children.Add(TrayPreview("4", dark, accent, 44));
                var time = Text("14:38",24,true);
                time.Margin = new Thickness(5, 0, 0, 0);
                time.VerticalAlignment = VerticalAlignment.Center;
                demo.Children.Add(time);
                Add(Card(demo,AccentSurface,20));
                Add(Button("Kom i gang",()=>Page(1),true));
                break;
            case 1:
                Add(Text("Velg utseende",32,true));
                var themes = new System.Windows.Controls.Primitives.UniformGrid { Columns = 2 };
                var lightTheme = ThemeChoice(false);
                lightTheme.Margin = new Thickness(0, 0, 7, 12);
                themes.Children.Add(lightTheme);
                themes.Children.Add(ThemeChoice(true));
                Add(themes);
                Add(Text("Aksentfarge",16,true));
                Add(AccentChoices());
                if (saved.Route is Route r)
                    Add(Button("Behold ruten",()=>{ draft=r; stop=null; Page(4); },true));
                Add(Button(saved.Route==null ? "Finn stoppested":"Velg ny rute",()=>Page(2),saved.Route==null));
                break;
            case 2:
            case 3:
                Picker(step==2);
                break;
            case 4:
                var route=draft!;
                Add(Text("Din rute",32,true));
                var routeLabel = $"{route.Line} mot {route.Dest}";
                if (!string.IsNullOrWhiteSpace(route.Stop)) routeLabel += "\n" + route.Stop;
                Add(Text(routeLabel,16,false,Muted));
                Add(Text("Rutenavn",15,true));
                var name=Input(route.Name);
                Add(name);
                Add(StartupSwitch());
                Add(TrayGuide());
                Add(Button("Lagre",()=>Save(route with {
                    Name=string.IsNullOrWhiteSpace(name.Text) ? route.Dest:name.Text.Trim()
                },startup),true));
                break;
        }
    }

    void Picker(bool stops)
    {
        body.Children.Add(Text(stops ? "Stoppested":"Linje og retning",32,true));
        body.Children.Add(Text(stops ? "Søk etter stoppested":$"{stop!.Name} · Søk etter linje eller mål",15,false,Muted));
        var input=Input(stops ? search:"");
        body.Children.Add(input);
        var rows=new StackPanel();
        body.Children.Add(rows);
        Departure[]? lines=null;
        void Note(string text) { rows.Children.Clear(); rows.Children.Add(Text(text,15,false,Muted)); }
        async void Load()
        {
            lookup?.Cancel();
            var source=lookup=new CancellationTokenSource();
            var token=source.Token;
            var query=input.Text.Trim();
            try {
                if (stops) {
                    search=input.Text;
                    if (query.Length<2) { Note("Skriv minst to tegn."); return; }
                    Note("Søker …");
                    await System.Threading.Tasks.Task.Delay(350,token);
                    var items=await Entur.Search(query,token);
                    token.ThrowIfCancellationRequested();
                    rows.Children.Clear();
                    foreach(var s in items) rows.Children.Add(Button(s.Name,()=>{ stop=s; Page(3); }));
                } else {
                    if (lines==null) {
                        Note("Henter linjer …");
                        var calls=await Entur.Calls(stop!.Id,token);
                        token.ThrowIfCancellationRequested();
                        lines=calls.DistinctBy(c=>(c.Line,c.Dest)).OrderBy(c=>c.Line).ThenBy(c=>c.Dest).ToArray();
                    }
                    rows.Children.Clear();
                    foreach(var c in lines.Where(c=>$"{c.Line} {c.Dest}".Contains(query,StringComparison.OrdinalIgnoreCase)))
                        rows.Children.Add(Button($"{c.Line} mot {c.Dest}",()=>{
                            draft=new(stop!.Name,stop.Id,c.Line,c.Dest,stop.Name);
                            Page(4);
                        }));
                }
                if(rows.Children.Count==0) Note(stops ? "Ingen treff. Prøv et annet navn.":"Ingen treff blant de neste avgangene.");
            } catch(Exception) {
                if(token.IsCancellationRequested) return;
                Note("Kunne ikke hente data fra Entur.");
                rows.Children.Add(Button("Prøv igjen",Load));
            } finally {
                if(lookup==source) lookup=null;
                source.Dispose();
            }
        }
        input.TextChanged+=(_,_)=>Load();
        input.Loaded+=(_,_)=>input.Focus();
        Load();
    }

    void Open()
    {
        if(window!=null) { window.WindowState=WindowState.Normal; window.Activate(); return; }
        if(saved.Route==null) { Setup(); return; }
        Create(true);
        body=new StackPanel { Margin=new Thickness(22) };
        window!.Content=new ScrollViewer { Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto };
        Render();
        window.Show();
    }

    void ShowCalls(Route r,Departure[] calls,DateTimeOffset now,string status)
    {
        body.Children.Clear();
        void Add(UIElement e) => body.Children.Add(e);
        Add(Text(r.Name,26,true));
        Add(Text($"{r.Line} mot {r.Dest}",15,false,Muted));
        var info=new StackPanel();
        if(calls.Length>0) {
            var first=calls[0];
            info.Children.Add(Text(first.Minutes(now)==0 ? "Nå":$"{first.Minutes(now)} min",44,true));
            var detail = Text($"{first.At.LocalDateTime:HH:mm} · {(first.Live ? "Sanntid":"Rutetid")}",14,false,Muted);
            detail.Margin = new Thickness(0);
            info.Children.Add(detail);
        } else info.Children.Add(Text(status,18,true));
        Add(Card(info,AccentSurface,16));

        var later = new StackPanel();
        foreach(var c in calls.Skip(1))
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            var minutes = Text($"{c.Minutes(now)} min",15,true);
            minutes.Margin = new Thickness(12,0,0,0);
            DockPanel.SetDock(minutes, Dock.Right);
            row.Children.Add(minutes);
            var detail = Text($"{c.At.LocalDateTime:HH:mm} · {(c.Live ? "Sanntid":"Rutetid")}",14,false,Muted);
            detail.Margin = new Thickness(0);
            row.Children.Add(detail);
            later.Children.Add(row);
        }
        if (later.Children.Count > 0) Add(Card(later,Paper,14));

        if (calls.Length > 0 || fetched != default)
            Add(Text(request!=null ? "Oppdaterer …" : offline ? "Prøver igjen automatisk" : $"Entur · Oppdatert {fetched:HH:mm}",12,false,Muted));
        var actions = new WrapPanel();
        void ActionButton(string label, Action run)
        {
            var button = Button(label,run,compact:true);
            button.Margin = new Thickness(0,0,6,6);
            actions.Children.Add(button);
        }
        ActionButton("Oppdater",()=>{ if(request==null) Update(); });
        ActionButton("Kart",()=> {
            try { Process.Start(new ProcessStartInfo("https://entur.no/kart/stoppested?id="+Uri.EscapeDataString(r.Id)){UseShellExecute=true}); }
            catch { MessageBox.Show("Kunne ikke åpne nettleseren."); }
        });
        ActionButton("Innstillinger",Setup);
        Add(actions);
    }
}
