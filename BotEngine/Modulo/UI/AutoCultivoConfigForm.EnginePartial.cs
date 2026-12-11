using System.Linq;
using System.Windows.Forms;

namespace Full_Bot
{
    public partial class BotEngine
    {
        partial void OpenAutoCultivoConfigFormCore(IWin32Window owner)
        {
            if (CharConfig == null)
                LoadCharConfig();

            using (var form = new AutoCultivoConfigForm(this, _charConfigManager))
            {
                if (owner != null)
                    form.ShowDialog(owner);
                else
                    form.ShowDialog();
            }
        }

        public void AttachAutoCultivoConfigButton(TabControl tabControl, string tabTitleContains = "Cultivo")
        {
            if (tabControl == null)
                return;

            TabPage targetTab = tabControl.TabPages
                .Cast<TabPage>()
                .FirstOrDefault(tp => tp.Text.IndexOf(tabTitleContains, System.StringComparison.OrdinalIgnoreCase) >= 0)
                ?? tabControl.TabPages.Cast<TabPage>().FirstOrDefault();

            if (targetTab == null)
                return;

            var btnOpen = new Button
            {
                Name = "btnOpenAutoCultivoConfig",
                Text = "Configurar Auto Cultivo Solo",
                Size = new System.Drawing.Size(210, 32),
                Location = new System.Drawing.Point(12, 12)
            };
            btnOpen.Click += (s, e) => OpenAutoCultivoConfigForm(targetTab.FindForm());

            targetTab.Controls.Add(btnOpen);
        }
    }
}