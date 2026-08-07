using System.Runtime.InteropServices;
using Microsoft.FlightSimulator.SimConnect;

namespace FlightdeckNexus.Companion;

public sealed class SimConnectReader : IDisposable
{
    public const int MessageId = 0x0402;
    private enum Definition { Aircraft }
    private enum Request { Aircraft }
    private SimConnect? connection;
    private readonly IntPtr windowHandle;
    private readonly GsxStateReader gsx = new();

    public event Action<string>? StatusChanged;
    public event Action<TelemetrySample>? SampleReceived;
    public bool IsConnected => connection is not null;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi, Pack = 1)]
    private struct AircraftData
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string title;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string model;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string registration;
        public double latitude, longitude, altitudeFt, groundSpeedKt, onGround, engine1, fuelGallons, fuelWeightLbPerGallon, verticalSpeedFpm, zuluYear, zuluMonth, zuluDay, zuluSeconds;
    }

    public SimConnectReader(IntPtr windowHandle) => this.windowHandle = windowHandle;

    public void Connect()
    {
        if (connection is not null) return;
        try
        {
            connection = new SimConnect("Flightdeck Nexus", windowHandle, MessageId, null, 0);
            connection.OnRecvOpen += (_, _) => StatusChanged?.Invoke("Connected to Microsoft Flight Simulator");
            connection.OnRecvQuit += (_, _) => Disconnect("Simulator closed");
            connection.OnRecvException += (_, data) => StatusChanged?.Invoke($"SimConnect exception {data.dwException}");
            connection.OnRecvSimobjectData += OnData;
            DefineAircraft();
            connection.RegisterDataDefineStruct<AircraftData>(Definition.Aircraft);
            connection.RequestDataOnSimObject(Request.Aircraft, Definition.Aircraft, SimConnect.SIMCONNECT_OBJECT_ID_USER, SIMCONNECT_PERIOD.SECOND, SIMCONNECT_DATA_REQUEST_FLAG.DEFAULT, 0, 0, 0);
            StatusChanged?.Invoke("Opening SimConnect…");
        }
        catch (COMException) { Disconnect("MSFS not available — retrying"); }
    }

    private void DefineAircraft()
    {
        Add("TITLE", null, SIMCONNECT_DATATYPE.STRING256);Add("ATC MODEL", null, SIMCONNECT_DATATYPE.STRING32);Add("ATC ID", null, SIMCONNECT_DATATYPE.STRING32);
        Add("PLANE LATITUDE", "degrees");Add("PLANE LONGITUDE", "degrees");Add("PLANE ALTITUDE", "feet");Add("GROUND VELOCITY", "knots");Add("SIM ON GROUND", "bool");Add("GENERAL ENG COMBUSTION:1", "bool");Add("FUEL TOTAL QUANTITY", "gallons");Add("FUEL WEIGHT PER GALLON", "pounds");Add("VERTICAL SPEED", "feet per minute");Add("ZULU YEAR", "number");Add("ZULU MONTH OF YEAR", "number");Add("ZULU DAY OF MONTH", "number");Add("ZULU TIME", "seconds");
    }

    private void Add(string name, string? units, SIMCONNECT_DATATYPE type = SIMCONNECT_DATATYPE.FLOAT64) => connection!.AddToDataDefinition(Definition.Aircraft, name, units, type, 0, SimConnect.SIMCONNECT_UNUSED);

    private void OnData(SimConnect _, SIMCONNECT_RECV_SIMOBJECT_DATA data)
    {
        if ((Request)data.dwRequestID != Request.Aircraft || data.dwData[0] is not AircraftData raw) return;
        var simTime = BuildZulu(raw);
        var sample = new TelemetrySample(1, DateTime.UtcNow, simTime, "MSFS SimConnect companion", new(raw.model?.Trim() ?? "", raw.title?.Trim() ?? "Unknown aircraft", raw.registration?.Trim() ?? ""), new(raw.latitude, raw.longitude, raw.altitudeFt, raw.groundSpeedKt), new(Math.Round(raw.fuelGallons * raw.fuelWeightLbPerGallon / 2.2046226218)), raw.onGround > .5, raw.engine1 > .5, Phase(raw), gsx.Read());
        SampleReceived?.Invoke(sample);
    }

    private static DateTime BuildZulu(AircraftData raw)
    {
        try { return new DateTime((int)raw.zuluYear, (int)raw.zuluMonth, (int)raw.zuluDay, 0, 0, 0, DateTimeKind.Utc).AddSeconds(raw.zuluSeconds); }
        catch { return DateTime.UtcNow; }
    }

    private static string Phase(AircraftData raw) => raw.onGround > .5 && raw.engine1 < .5 ? "turnaround" : raw.onGround > .5 && raw.groundSpeedKt < 2 ? "ground" : raw.onGround > .5 ? "taxi" : raw.verticalSpeedFpm > 300 ? "climb" : raw.verticalSpeedFpm < -300 ? "descent" : "cruise";
    public void ReceiveMessage() { try { connection?.ReceiveMessage(); } catch (COMException) { Disconnect("Connection interrupted — retrying"); } }
    public void Disconnect(string status = "Disconnected") { connection?.Dispose();connection = null;StatusChanged?.Invoke(status); }
    public void Dispose() => Disconnect();
}
