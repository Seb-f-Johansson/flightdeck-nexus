namespace FlightdeckNexus.Companion;

public sealed class CompanionForm : Form
{
    private readonly Label connection = new() { Text = "Starting…", AutoSize = true, Font = new("Segoe UI", 13, FontStyle.Bold) };
    private readonly Label aircraft = new() { Text = "No aircraft data", AutoSize = true };
    private readonly Label delivery = new() { Text = "No telemetry delivered", AutoSize = true };
    private readonly Label gsx = new() { Text = "GSX observer waiting", AutoSize = true };
    private readonly ListBox log = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer reconnect = new() { Interval = 5000 };
    private readonly NotifyIcon tray;
    private readonly SimConnectReader reader;
    private readonly TelemetryPublisher publisher;
    private CancellationTokenSource cancellation = new();

    public CompanionForm()
    {
        Text = "Flightdeck Nexus Companion";Width = 650;Height = 430;MinimumSize = new(560,360);StartPosition = FormStartPosition.CenterScreen;
        var url = Environment.GetEnvironmentVariable("FLIGHTDECK_URL") ?? "http://localhost:4173";
        var token = Environment.GetEnvironmentVariable("FLIGHTDECK_BRIDGE_TOKEN") ?? "local-development";
        publisher = new(url, token);reader = new(Handle);reader.StatusChanged += OnStatus;reader.SampleReceived += OnSample;
        var heading = new Label { Text = "FLIGHTDECK NEXUS", AutoSize = true, ForeColor = Color.FromArgb(83,110,49), Font = new("Segoe UI",9,FontStyle.Bold) };
        var endpoint = new Label { Text = $"EFB endpoint  {url}", AutoSize = true, ForeColor = Color.DimGray };
        var status = new FlowLayoutPanel { Dock=DockStyle.Top,Height=145,FlowDirection=FlowDirection.TopDown,Padding=new(18),WrapContents=false };
        status.Controls.AddRange([heading,connection,aircraft,delivery,gsx,endpoint]);Controls.Add(log);Controls.Add(status);
        tray = new NotifyIcon { Icon=SystemIcons.Application,Text="Flightdeck Nexus Companion",Visible=true,ContextMenuStrip=new ContextMenuStrip() };
        tray.ContextMenuStrip.Items.Add("Open",null,(_,_)=>ShowFromTray());tray.ContextMenuStrip.Items.Add("Exit",null,(_,_)=>Close());tray.DoubleClick += (_,_)=>ShowFromTray();
        Resize += (_,_)=>{if(WindowState==FormWindowState.Minimized){Hide();tray.ShowBalloonTip(1500,"Flightdeck Nexus","Companion continues in the background",ToolTipIcon.Info);}};
        reconnect.Tick += (_,_)=>{if(!reader.IsConnected)reader.Connect();};Shown += (_,_)=>{reader.Connect();reconnect.Start();};
        if(token=="local-development")AddLog("Warning: using the development bridge token");
    }

    protected override void WndProc(ref Message message){if(message.Msg==SimConnectReader.MessageId)reader.ReceiveMessage();base.WndProc(ref message);}
    private void OnStatus(string value){if(InvokeRequired){BeginInvoke(()=>OnStatus(value));return;}connection.Text=value;AddLog(value);}
    private async void OnSample(TelemetrySample sample)
    {
        if(InvokeRequired){BeginInvoke(()=>OnSample(sample));return;}aircraft.Text=$"{sample.aircraft.title} · {sample.aircraft.registration} · {sample.fuel.totalKg:N0} kg fuel";gsx.Text=sample.gsx is null?"GSX observer waiting for version adapter":$"GSX live · {sample.gsx.Count} services";
        try{await publisher.PublishAsync(sample,cancellation.Token);delivery.Text=$"Telemetry delivered · {DateTime.Now:T}";}catch(Exception error){delivery.Text="EFB delivery failed";AddLog(error.Message);}
    }
    private void AddLog(string value){log.Items.Insert(0,$"{DateTime.Now:T}  {value}");while(log.Items.Count>100)log.Items.RemoveAt(log.Items.Count-1);}
    private void ShowFromTray(){Show();WindowState=FormWindowState.Normal;Activate();}
    protected override void OnFormClosed(FormClosedEventArgs e){reconnect.Stop();cancellation.Cancel();reader.Dispose();publisher.Dispose();tray.Dispose();cancellation.Dispose();base.OnFormClosed(e);}
}
