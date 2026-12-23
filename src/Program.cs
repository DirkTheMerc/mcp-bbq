using System;
using System.IO;
using System.Windows.Forms;
using Map = System.Collections.Generic.Dictionary<string,object>;

class Program {
    [STAThread]
    static int Main(string[] args) {
        if (args.Length == 1 && args[0] == "alarm") return Alarm.Run();
        if (args.Length == 1 && args[0] == "dashboard") {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Dashboard());
            return 0;
        }
        if (args.Length == 0) {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new InboxWindow());
            return 0;
        }
        using (var input = new StreamReader(Console.OpenStandardInput(), Store.Utf8))
        using (var output = new StreamWriter(Console.OpenStandardOutput(), Store.Utf8) { AutoFlush = true }) {
            if (args[0] == "mcp") {
                string line;
                while ((line = input.ReadLine()) != null) {
                    string response = Mcp.Reply(line);
                    if (response != null) output.WriteLine(response);
                }
                return 0;
            }
            if (args[0] != "hook") return 2;
            try {
                var ev = Store.Json.Deserialize<Map>(input.ReadToEnd());
                output.WriteLine(Store.Json.Serialize(Hooks.Process(ev)));
            } catch (Exception) {
                output.WriteLine(Store.Json.Serialize(new {
                    systemMessage = "BBQ (Backburner Queue) could not process this event. Check the local inbox before assuming a reminder was saved or delivered."
                }));
            }
            return 0;
        }
    }
}
