using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;

[assembly: ExtensionApplication(typeof(RoadTcvn.Civil.PluginApp))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.ImportCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.CheckCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.CrossSectionCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.SetupCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.QuantityCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.AssemblyCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.CorridorCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.SheetCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.SectionSheetCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.IntersectionCommands))]

namespace RoadTcvn.Civil;

/// <summary>Điểm khởi động plugin khi Civil 3D nạp DLL.</summary>
public sealed class PluginApp : IExtensionApplication
{
    public void Initialize()
    {
        var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
        ed?.WriteMessage("\nRoadTcvn đã nạp. Lệnh: TCVN_THIETLAP, TCVN_NHAPTD, TCVN_NHAPTN, TCVN_KIEMTRATUYEN, TCVN_MATCAT, TCVN_CORRIDOR, TCVN_KHOILUONG, TCVN_VETD, TCVN_VETN, TCVN_DANTN, TCVN_NUTGIAO.\n");
    }

    public void Terminate() { }
}
