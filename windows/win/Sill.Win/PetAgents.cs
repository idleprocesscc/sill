using System.Diagnostics;
using System.IO;
using WF = System.Windows.Forms;

namespace Sill;

sealed partial class Pet
{
    Agents? agents;
    bool mateOn;
    string mateKind = "";

    void MatesTick()
    {
        if (agents == null) return;
        agents.Tick();
        var pref = ud.Str("mate") ?? "auto";
        Agents.One? chosen = null;
        var L = agents.Snapshot();
        if (pref != "off")
        {
            chosen = pref == "auto"
                ? L.FirstOrDefault(x => x.On)
                : L.FirstOrDefault(x => x.Key == pref && x.On);
        }
        bool on = chosen != null;
        string kind = chosen?.Kind ?? "";
        if (on != mateOn || kind != mateKind)
        {
            mateOn = on;
            mateKind = kind;
            if (Debug) Log.W("mate busy " + (on ? kind : "off") + (chosen != null ? " " + chosen.Key : ""));
            Js($"pet.busy({(on ? Q(kind) : "false")})");
        }
        DucksCount(chosen, L);
        foreach (var d in agents.TakeDone())
        {
            if (pref == "off" || pref != "auto" && d.One.Key != pref) continue;
            if (d.Seconds <= 20 && !d.One.Bad) continue;
            if (Debug) Log.W("mate done " + (d.One.Bad ? "bad" : "ok") + " " + d.One.Key);
            Js($"pet.done({(d.One.Bad ? "false" : "true")})");
        }
    }

    void DoMate(string key)
    {
        ud.Set("mate", string.IsNullOrEmpty(key) ? "auto" : key);
        if (Debug) Log.W("mate select " + (ud.Str("mate") ?? ""));
    }

    void MateMenu(WF.ToolStripMenuItem head)
    {
        var items = head.DropDownItems;
        var pref = ud.Str("mate") ?? "auto";
        var auto = new WF.ToolStripMenuItem(Tr("谁在忙就陪谁")) { Checked = pref == "auto" };
        auto.Click += (_, _) => DoMate("auto");
        items.Add(auto);

        var all = agents?.Snapshot() ?? new List<Agents.One>();
        var now = DateTime.UtcNow;
        var pin = pref is "auto" or "off" ? null : all.FirstOrDefault(x => x.Key == pref);
        var L = all.Where(x => !x.Bg && x.Key != pin?.Key && (x.On || now - x.Seen < Agents.Live)).ToList();
        static string Label(Agents.One o) => Agents.Call(o) + (o.Wait ? "  ✋" : o.On ? "  ●" : o.Bad ? "  !" : "");
        WF.ToolStripMenuItem Row(Agents.One o, string label)
        {
            var row = new WF.ToolStripMenuItem(label) { Checked = pref == o.Key, ToolTipText = o.Dir };
            var key = o.Key;
            row.Click += (_, _) => DoMate(key);
            return row;
        }
        if (pin != null)
        {
            items.Add(Row(pin, Label(pin) + "  · " + pin.App));
            items.Add(new WF.ToolStripSeparator());
        }
        foreach (var g in L.GroupBy(x => x.App))
        {
            items.Add(new WF.ToolStripMenuItem(g.Key) { Enabled = false });
            foreach (var o in g.Take(3)) items.Add(Row(o, Label(o)));
            if (g.Count() > 3)
            {
                var more = new WF.ToolStripMenuItem(Tr("更多…"));
                foreach (var o in g.Skip(3)) more.DropDownItems.Add(Row(o, Label(o)));
                items.Add(more);
            }
        }
        if (L.Count == 0 && pin == null)
            items.Add(new WF.ToolStripMenuItem(Tr("还没发现 Codex、Claude Code 或 WorkBuddy")) { Enabled = false });
        items.Add(new WF.ToolStripSeparator());
        var off = new WF.ToolStripMenuItem(Tr("谁也不陪")) { Checked = pref == "off" };
        off.Click += (_, _) => DoMate("off");
        items.Add(off);
        items.Add(new WF.ToolStripSeparator());
        var help = new WF.ToolStripMenuItem(Tr("Agent hook 接入说明"));
        help.Click += (_, _) =>
        {
            var f = Path.Combine(AppContext.BaseDirectory, "AGENT_HOOKS.md");
            if (!File.Exists(f)) return;
            try { Process.Start(new ProcessStartInfo(f) { UseShellExecute = true }); } catch { }
        };
        items.Add(help);
        items.Add(new WF.ToolStripSeparator());
        var nodItem = new WF.ToolStripMenuItem(Tr("喊我审批"), Pic("图标-点牌")) { Checked = ud.Bool("nod") };
        nodItem.Click += (_, _) => DoNod();
        items.Add(nodItem);
    }
}
