using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using HeadFocus;

Console.OutputEncoding = Encoding.UTF8;

return args switch
{
    [] => RunTray(),
    ["list"] => List(),
    ["watch"] => await WatchAsync(),
    ["repair", var name] => Repair(name),
    _ => Help(),
};

static int RunTray()
{
    using var single = new Mutex(true, @"Local\HeadFocus", out var first);
    if (!first)
    {
        Console.WriteLine("O HeadFocus já está aberto, na bandeja do Windows.");
        return 3;
    }
    // Aberto com dois cliques, o console é só dele: dispensa a janela preta.
    if (Native.GetConsoleProcessList(new uint[2], 2) == 1) Native.FreeConsole();
    // O WinForms exige uma thread STA, e a principal não é por causa do await acima.
    var ui = new Thread(() =>
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
        Application.Run(new TrayApp());
    });
    ui.SetApartmentState(ApartmentState.STA);
    ui.Start();
    ui.Join();
    return 0;
}

static int Help()
{
    Console.WriteLine($"""
        HeadFocus: foco de janelas pela posição da cabeça

          (sem nada)      abre na bandeja do Windows
          list            mostra os fones com sensor e o que cada um oferece
          watch           mostra os ângulos ao vivo (C = recentralizar, Ctrl+C = sair)
          repair "NOME"   recria o sensor do fone no Windows (exige administrador)

        Criado por {AboutForm.Author}: {AboutForm.GitHub}
        """);
    return 1;
}

static int List()
{
    var trackers = AndroidHeadTracker.Find();
    foreach (var tracker in trackers)
        using (tracker)
        {
            Console.WriteLine(tracker.Name);
            foreach (var sensor in tracker.Sensors) Console.WriteLine($"  - {sensor}");
        }
    return trackers.Count > 0 ? 0 : NotFound();
}

static int NotFound()
{
    var devices = BluetoothRepair.ConnectedDevices();
    if (devices.Count == 0)
    {
        Console.WriteLine("Nenhum aparelho Bluetooth conectado. Ligue o fone e conecte-o a este PC.");
        return 2;
    }
    Console.WriteLine("O sensor de cabeça ainda NÃO está disponível. Aparelhos Bluetooth conectados:");
    foreach (var device in devices)
        Console.WriteLine($"  - {device.Name}" + (SensorDriver.FindFailedSensor(device.Address) is null
            ? "" : " (o sensor existe, mas o driver falhou: use repair)"));
    Console.WriteLine("Como administrador, rode: HeadFocus repair \"NOME DO FONE\"");
    return 2;
}

static async Task<int> WatchAsync()
{
    var trackers = AndroidHeadTracker.Find();
    if (trackers.Count == 0) return NotFound();
    foreach (var extra in trackers.Skip(1)) extra.Dispose();

    using var tracker = trackers[0];
    using var stop = new CancellationTokenSource();
    Console.CancelKeyPress += (_, e) => { e.Cancel = true; stop.Cancel(); };
    Console.WriteLine($"{tracker.Name}: olhe para o centro da tela. C recentraliza, Ctrl+C sai.");

    Quaternion? center = null;
    var reference = 0;
    var count = 0;
    var clock = Stopwatch.StartNew();
    await foreach (var sample in tracker.ReadAsync(stop.Token))
    {
        var recenter = !Console.IsInputRedirected && Console.KeyAvailable
            && Console.ReadKey(intercept: true).Key == ConsoleKey.C;
        if (center is null || recenter || sample.ReferenceId != reference) center = sample.Orientation;
        reference = sample.ReferenceId;

        var pose = HeadPose.Relative(center.Value, sample.Orientation);
        Console.Write($"\rdireita/esquerda {pose.Yaw,7:0.0}°   cima/baixo {pose.Pitch,7:0.0}°   " +
            $"inclinação {pose.Roll,7:0.0}°   {++count / clock.Elapsed.TotalSeconds,5:0.0} leituras/s ");
    }
    Console.WriteLine();
    return 0;
}

static int Repair(string name)
{
    if (!Environment.IsPrivilegedProcess)
    {
        Console.WriteLine("Abra o terminal como administrador para usar o reparo.");
        return 5;
    }
    var existing = AndroidHeadTracker.Find();
    if (existing.Count > 0)
    {
        existing.ForEach(t => t.Dispose());
        Console.WriteLine("O sensor já está disponível, nada a reparar.");
        return 0;
    }
    // Nome exato, para nunca mexer em um teclado ou mouse Bluetooth por engano.
    var matches = BluetoothRepair.ConnectedDevices().Where(d => d.Name == name).ToList();
    if (matches.Count != 1)
    {
        Console.WriteLine($"Esperava um aparelho conectado chamado \"{name}\", encontrei {matches.Count}.");
        return 2;
    }
    var failed = SensorDriver.FindFailedSensor(matches[0].Address);
    if (failed is null)
    {
        Console.WriteLine("Religando o serviço HID do fone...");
        BluetoothRepair.RestartHidService(matches[0]);
        for (var attempt = 0; attempt < 15 && failed is null; attempt++)
        {
            Thread.Sleep(1000);
            if (SensorReady()) return 0;
            failed = SensorDriver.FindFailedSensor(matches[0].Address);
        }
    }
    if (failed is not null)
    {
        Console.WriteLine($"O driver do sensor falhou. Trocando pelo HID genérico da Microsoft: {failed}");
        SensorDriver.UseGenericHid(failed);
        for (var attempt = 0; attempt < 10; attempt++)
        {
            Thread.Sleep(1000);
            if (SensorReady()) return 0;
        }
    }
    Console.WriteLine("O sensor não apareceu. Desligue e ligue o fone e rode: HeadFocus list");
    return 4;
}

static bool SensorReady()
{
    var trackers = AndroidHeadTracker.Find();
    trackers.ForEach(t => t.Dispose());
    if (trackers.Count > 0) Console.WriteLine("Sensor encontrado. Rode: HeadFocus watch");
    return trackers.Count > 0;
}

internal static class Native
{
    [DllImport("kernel32.dll")] public static extern uint GetConsoleProcessList(uint[] processes, uint count);
    [DllImport("kernel32.dll")] public static extern bool FreeConsole();
}
