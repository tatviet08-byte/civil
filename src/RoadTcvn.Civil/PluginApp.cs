using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.Runtime;

[assembly: ExtensionApplication(typeof(RoadTcvn.Civil.PluginApp))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.ImportCommands))]
[assembly: CommandClass(typeof(RoadTcvn.Civil.Commands.CheckCommands))]

namespace RoadTcvn.Civil;

/// <summary>Điểm khởi động plugin khi Civil 3D nạp DLL.</summary>
public sealed class PluginApp : IExtensionApplication
{
    public void Initialize()
    {
        var ed = Application.DocumentManager.MdiActiveDocument?.Editor;
        ed?.WriteMessage("\nRoadTcvn đã nạp. Lệnh: TCVN_NHAPTD (nhập trắc dọc), TCVN_KIEMTRATUYEN (kiểm tra tuyến).\n");
    }

    public void Terminate() { }
}
