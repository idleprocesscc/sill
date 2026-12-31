using System.IO;
using WF = System.Windows.Forms;
using SD = System.Drawing;

namespace Sill;

sealed partial class Pet
{
    void DoGone()
    {
        using (var f = new WF.Form
        {
            Text = Tr("卸载 Sill？"), FormBorderStyle = WF.FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
            StartPosition = WF.FormStartPosition.CenterScreen, AutoSize = true, AutoSizeMode = WF.AutoSizeMode.GrowAndShrink,
            Padding = new WF.Padding(12), TopMost = true, ShowInTaskbar = false,
        })
        {
            var t = new WF.FlowLayoutPanel { FlowDirection = WF.FlowDirection.TopDown, AutoSize = true };
            t.Controls.Add(new WF.Label { Text = Tr("卸载 Sill？"), AutoSize = true, Font = new SD.Font(WF.Control.DefaultFont.FontFamily, 11f, SD.FontStyle.Bold), Margin = new WF.Padding(3, 3, 3, 8) });
            t.Controls.Add(new WF.Label { Text = Tr(GoneText), AutoSize = true, MaximumSize = new SD.Size((int)(460 * S), 0) });
            var row = new WF.FlowLayoutPanel { AutoSize = true, Margin = new WF.Padding(3, 12, 3, 3) };
            var yes = new WF.Button { Text = Tr("卸载"), DialogResult = WF.DialogResult.Yes, AutoSize = true, ForeColor = SD.Color.Firebrick };
            var no = new WF.Button { Text = Tr("取消"), DialogResult = WF.DialogResult.Cancel, AutoSize = true };
            row.Controls.Add(yes);
            row.Controls.Add(no);
            t.Controls.Add(row);
            f.Controls.Add(t);
            f.AcceptButton = no;
            f.CancelButton = no;
            f.Shown += (_, _) => { f.Activate(); no.Focus(); };
            if (f.ShowDialog() != WF.DialogResult.Yes) return;
        }
        timer.Stop();
        if (radio?.On == true) FmGo("off");
        nod?.Stop();
        foreach (System.Windows.Window x in System.Windows.Application.Current.Windows) x.Hide();
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
        var w = Gone.Here();
        var r = Gone.Run(w);
        var app = Path.TrimEndingDirectorySeparator(w.App);
        var s = (r.Bad.Count == 0 ? Tr("卸载好了") : Tr("卸载完了，有几步没做成：") + "\n" + string.Join("\n", r.Bad.Select(x => "· " + x))) + "\n\n"
            + Tr(r.AppOk ? "Sill 退出以后会删掉自己的程序文件夹：\n{}" : "Sill 的程序文件夹要你自己删：\n{}").Replace("{}", app);
        WF.MessageBox.Show(s, "Sill", WF.MessageBoxButtons.OK, r.Bad.Count == 0 && r.AppOk ? WF.MessageBoxIcon.Information : WF.MessageBoxIcon.Warning);
        try { Gone.Leave(r, w); } catch (Exception x) { Log.W("gone: " + x.Message); }
        Program.ReleaseSingleInstance();
        Environment.Exit(0);
    }

    const string GoneText = "会删掉：\n· 「喊我审批」装进各 agent 配置里的钩子（只拆 Sill 加的那几条，别的原样不动）\n· 剪贴板存档、便签和所有设置\n· 网页那半的缓存\n· Sill 本身（退出以后删掉程序文件夹）\n\n删了找不回来。";
}
