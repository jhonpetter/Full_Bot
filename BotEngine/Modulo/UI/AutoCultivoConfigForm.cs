using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Full_Bot
{
    public sealed class AutoCultivoConfigForm : Form
    {
        private sealed class WeaponOptionItem
        {
            public string Label { get; set; }
            public string SpecificType { get; set; }
            public override string ToString() => Label;
        }

        private sealed class MajorFilterItem
        {
            public string Label { get; set; }
            public uint MajorId { get; set; }
            public override string ToString() => Label;
        }

        private readonly BotEngine _engine;
        private readonly CharConfigManager _configManager;
        private readonly CharBotConfig _workingConfig;

        // 1. Char e Ataque
        private ComboBox _cmbCharBuild;
        private ComboBox _cmbAttackStyle;

        // 2. Auto Distribuir Pontos
        private CheckBox _chkPointsEnabled;
        private ComboBox _cmbPointsMode;

        // Modo 1: a cada level upado
        private Panel _pnlPointsEveryLevel;
        private TextBox _txtEveryCon;
        private TextBox _txtEveryInt;
        private TextBox _txtEveryStr;
        private TextBox _txtEveryDex;

        // Modo 2: nível ímpar e par
        private Panel _pnlPointsOddEven;
        private TextBox _txtOddCon;
        private TextBox _txtOddInt;
        private TextBox _txtOddStr;
        private TextBox _txtOddDex;
        private TextBox _txtEvenCon;
        private TextBox _txtEvenInt;
        private TextBox _txtEvenStr;
        private TextBox _txtEvenDex;

        // Modo 3: ciclo customizado com nível base / início único
        private Panel _pnlPointsCustomCycle;
        private TextBox _txtCustomStartLevel;
        private TextBox _txtCustomFirstLevels;
        private TextBox _txtCustomFirstCon;
        private TextBox _txtCustomFirstInt;
        private TextBox _txtCustomFirstStr;
        private TextBox _txtCustomFirstDex;
        private TextBox _txtCustomSecondLevels;
        private TextBox _txtCustomSecondCon;
        private TextBox _txtCustomSecondInt;
        private TextBox _txtCustomSecondStr;
        private TextBox _txtCustomSecondDex;

        // 3. Equipamentos (Auto Compra + Base/Intervalo + Locais X/Z + Preferência)
        private CheckBox _chkAutoBuyEquip;
        private TextBox _txtEquipStartLevel;
        private TextBox _txtEquipEveryXLevels;
        private TextBox _txtItemLocX1, _txtItemLocZ1;
        private TextBox _txtItemLocX2, _txtItemLocZ2;
        private TextBox _txtItemLocX3, _txtItemLocZ3;
        private ComboBox _cmbEquipPrefMode;
        private Panel _pnlEquipCustomize;
        private ComboBox _cmbArmorBuild;
        private ComboBox _cmbHelmetBuild;
        private ComboBox _cmbNecklaceBuild;
        private ComboBox _cmbBeltBuild;
        private ComboBox _cmbRingBuild;
        private ComboBox _cmbWeaponMajorFilter;
        private ComboBox _cmbWeaponSpecificFilter;

        // 4. Auto Compra de Skill + Locais X/Z
        private CheckBox _chkAutoBuySkill;
        private TextBox _txtSkillStartLevel;
        private TextBox _txtSkillEveryXLevels;
        private TextBox _txtSkillLocX1, _txtSkillLocZ1;
        private TextBox _txtSkillLocX2, _txtSkillLocZ2;
        private TextBox _txtSkillLocX3, _txtSkillLocZ3;
        private TextBox _txtPreferredSkillIds;
        private ComboBox _cmbSkillBuyChoice;
        private Panel _pnlSkillUpgradeList;
        private TextBox _txtUpgradeOnlySkillIds;
        private Panel _pnlSkillNewFromList;
        private TextBox _txtNewFromListSkillIds;

        // 5. Área de Mobs / Raio
        private CheckBox _chkKeepInMobRadius;
        private TextBox _txtMobAreaRadius;

        // 6. Macro de Ataque, AutoAtaque, Macro de Buff e Leitor de Ícones
        private CheckBox _chkAutoSkillAttack;
        private CheckBox _chkAutoAttackEnabled;
        private ComboBox _cmbSoloAttackMacro;
        private CheckBox _chkAutoBuffByIcon;
        private ComboBox _cmbSoloBuffMacro;
        private TextBox _txtBuffSkillId;
        private TextBox _txtBuffAnimSec;
        private TextBox _txtBuffIconIdManual;
        private Button _btnScanBuffIcon;
        private ListBox _lstBuffIconsPreview;

        private bool _suppressEvents = false;

        public AutoCultivoConfigForm(BotEngine engine, CharConfigManager configManager = null)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _configManager = configManager ?? new CharConfigManager();

            var sourceCfg = _engine.CharConfig ?? _configManager.LoadOrCreate(_engine.Player);
            uint charClass = _engine.Player != null ? _engine.Player.CharClass : 0u;
            sourceCfg.NormalizeCultivoSettings(charClass);
            _workingConfig = ClonePreservingAll(sourceCfg, charClass);

            string charTitle = string.IsNullOrWhiteSpace(_workingConfig.PlayerName)
                ? "Personagem"
                : _workingConfig.PlayerName;

            Text = $"Configuração Auto Cultivo Solo - {charTitle}";
            Size = new Size(1060, 960);
            MinimumSize = new Size(960, 820);
            StartPosition = FormStartPosition.CenterScreen;

            BuildUi();
            LoadValuesToUi();
        }

        private void BuildUi()
        {
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(10)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var scroll = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };

            var grid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Width = 1000,
                Padding = new Padding(4)
            };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            grid.Controls.Add(BuildCharAndPointsGroup(), 0, 0);
            grid.Controls.Add(BuildEquipPreferencesGroup(), 1, 0);
            grid.Controls.Add(BuildSkillsAndRadiusGroup(), 0, 1);
            grid.Controls.Add(BuildMacrosAndBuffGroup(), 1, 1);

            scroll.Controls.Add(grid);
            root.Controls.Add(scroll, 0, 0);

            var footer = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 8, 4, 0)
            };

            var btnSave = new Button
            {
                Text = "Salvar Auto Cultivo (.json)",
                Size = new Size(210, 36),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnSave.Click += OnSaveClick;

            footer.Controls.Add(btnSave);
            root.Controls.Add(footer, 0, 1);

            Controls.Add(root);
        }

        private GroupBox BuildCharAndPointsGroup()
        {
            var grp = new GroupBox
            {
                Text = "Personagem, Ataque e Distribuição de Pontos",
                Size = new Size(488, 535),
                Margin = new Padding(4)
            };

            var lblChar = new Label { Text = "Tipo do Char:", Location = new Point(12, 28), AutoSize = true };
            _cmbCharBuild = new ComboBox
            {
                Location = new Point(105, 24),
                Width = 120,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbCharBuild.Items.AddRange(new object[] { "Pesado", "Leve", "Mágico" });
            _cmbCharBuild.SelectedIndexChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                SyncDefaultsFromCharBuild(GetSelectedBuild(_cmbCharBuild));
            };

            var lblAtkStyle = new Label { Text = "Tipo de Ataque:", Location = new Point(235, 28), AutoSize = true };
            _cmbAttackStyle = new ComboBox
            {
                Location = new Point(325, 24),
                Width = 150,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbAttackStyle.Items.AddRange(new object[] { "Somente Skill", "Skill + AutoAtaque" });

            _chkPointsEnabled = new CheckBox
            {
                Text = "Auto Distribuir Pontos",
                Location = new Point(12, 60),
                AutoSize = true
            };

            var lblPtsMode = new Label { Text = "Modo:", Location = new Point(185, 62), AutoSize = true };
            _cmbPointsMode = new ComboBox
            {
                Location = new Point(230, 58),
                Width = 245,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbPointsMode.Items.AddRange(new object[]
            {
                "1 - A cada Level Upado (CON, INT, STR, DES)",
                "2 - Level Ímpar e Par",
                "3 - Ciclo Customizado por Level"
            });
            _cmbPointsMode.SelectedIndexChanged += (s, e) => UpdatePointsModePanels();

            // Modo 1: a cada level upado
            _pnlPointsEveryLevel = new Panel { Location = new Point(12, 92), Size = new Size(463, 72), BorderStyle = BorderStyle.FixedSingle };
            _pnlPointsEveryLevel.Controls.Add(new Label { Text = "A cada level upado:", Location = new Point(8, 8), AutoSize = true });
            _txtEveryCon = AddStatInputs(_pnlPointsEveryLevel, 8, 32, "CON", "INT", "STR", "DES", out _txtEveryInt, out _txtEveryStr, out _txtEveryDex);

            // Modo 2: nível ímpar e par
            _pnlPointsOddEven = new Panel { Location = new Point(12, 92), Size = new Size(463, 115), BorderStyle = BorderStyle.FixedSingle, Visible = false };
            _pnlPointsOddEven.Controls.Add(new Label { Text = "Nível Ímpar:", Location = new Point(8, 10), AutoSize = true });
            _txtOddCon = AddStatInputs(_pnlPointsOddEven, 8, 30, "CON", "INT", "STR", "DES", out _txtOddInt, out _txtOddStr, out _txtOddDex);
            _pnlPointsOddEven.Controls.Add(new Label { Text = "Nível Par:", Location = new Point(8, 62), AutoSize = true });
            _txtEvenCon = AddStatInputs(_pnlPointsOddEven, 8, 82, "CON", "INT", "STR", "DES", out _txtEvenInt, out _txtEvenStr, out _txtEvenDex);

            // Modo 3: ciclo customizado alternado a partir de nível base / início único
            _pnlPointsCustomCycle = new Panel { Location = new Point(12, 92), Size = new Size(463, 205), BorderStyle = BorderStyle.FixedSingle, Visible = false };

            _pnlPointsCustomCycle.Controls.Add(new Label { Text = "Lvl base / início:", Location = new Point(8, 10), AutoSize = true });
            _txtCustomStartLevel = new TextBox { Location = new Point(106, 7), Width = 48 };

            _pnlPointsCustomCycle.Controls.Add(new Label { Text = "Qtd Lvls 1:", Location = new Point(172, 10), AutoSize = true });
            _txtCustomFirstLevels = new TextBox { Location = new Point(238, 7), Width = 45 };

            _txtCustomFirstCon = AddStatInputs(_pnlPointsCustomCycle, 8, 40, "CON", "INT", "STR", "DES", out _txtCustomFirstInt, out _txtCustomFirstStr, out _txtCustomFirstDex);

            _pnlPointsCustomCycle.Controls.Add(new Label { Text = "2ª Etapa (após 1ª) - Qtd Lvls 2:", Location = new Point(8, 84), AutoSize = true });
            _txtCustomSecondLevels = new TextBox { Location = new Point(202, 81), Width = 45 };

            _txtCustomSecondCon = AddStatInputs(_pnlPointsCustomCycle, 8, 114, "CON", "INT", "STR", "DES", out _txtCustomSecondInt, out _txtCustomSecondStr, out _txtCustomSecondDex);

            _pnlPointsCustomCycle.Controls.Add(new Label
            {
                Text = "Inicia e calcula a posição do ciclo a partir do Lvl base / início, alternando 1ª e 2ª etapa.",
                Location = new Point(8, 160),
                AutoSize = true,
                ForeColor = SystemColors.GrayText
            });

            _pnlPointsCustomCycle.Controls.AddRange(new Control[]
            {
                _txtCustomStartLevel,
                _txtCustomFirstLevels,
                _txtCustomSecondLevels
            });

            grp.Controls.AddRange(new Control[]
            {
                lblChar, _cmbCharBuild,
                lblAtkStyle, _cmbAttackStyle,
                _chkPointsEnabled, lblPtsMode, _cmbPointsMode,
                _pnlPointsEveryLevel, _pnlPointsOddEven, _pnlPointsCustomCycle
            });

            return grp;
        }

        private static TextBox AddStatInputs(
            Control parent,
            int x,
            int y,
            string l1, string l2, string l3, string l4,
            out TextBox tb2, out TextBox tb3, out TextBox tb4)
        {
            parent.Controls.Add(new Label { Text = l1 + ":", Location = new Point(x, y + 3), AutoSize = true });
            var tb1 = new TextBox { Location = new Point(x + 36, y), Width = 42 };

            parent.Controls.Add(new Label { Text = l2 + ":", Location = new Point(x + 84, y + 3), AutoSize = true });
            tb2 = new TextBox { Location = new Point(x + 116, y), Width = 42 };

            parent.Controls.Add(new Label { Text = l3 + ":", Location = new Point(x + 164, y + 3), AutoSize = true });
            tb3 = new TextBox { Location = new Point(x + 196, y), Width = 42 };

            parent.Controls.Add(new Label { Text = l4 + ":", Location = new Point(x + 244, y + 3), AutoSize = true });
            tb4 = new TextBox { Location = new Point(x + 276, y), Width = 42 };

            parent.Controls.AddRange(new Control[] { tb1, tb2, tb3, tb4 });
            return tb1;
        }

        private void AddLocationRow(
            Control parent,
            int x,
            int y,
            string labelText,
            out TextBox tbX,
            out TextBox tbZ)
        {
            parent.Controls.Add(new Label { Text = labelText, Location = new Point(x, y + 3), AutoSize = true });

            parent.Controls.Add(new Label { Text = "X:", Location = new Point(x + 58, y + 3), AutoSize = true });
            tbX = new TextBox { Location = new Point(x + 76, y), Width = 62 };

            parent.Controls.Add(new Label { Text = "Z:", Location = new Point(x + 144, y + 3), AutoSize = true });
            tbZ = new TextBox { Location = new Point(x + 162, y), Width = 62 };

            TextBox targetX = tbX;
            TextBox targetZ = tbZ;
            var btnCapture = new Button
            {
                Text = "Pos Atual",
                Location = new Point(x + 230, y - 1),
                Size = new Size(76, 23)
            };
            btnCapture.Click += (s, e) => OnCaptureLocationClick(targetX, targetZ);

            parent.Controls.AddRange(new Control[] { tbX, tbZ, btnCapture });
        }

        private void OnCaptureLocationClick(TextBox tbX, TextBox tbZ)
        {
            var p = _engine.Player;
            if (p == null || p.Base == 0u)
            {
                MessageBox.Show("Player não encontrado ou deslogado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (tbX != null)
                tbX.Text = p.X.ToString("0.##", CultureInfo.InvariantCulture);
            if (tbZ != null)
                tbZ.Text = p.Z.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private GroupBox BuildEquipPreferencesGroup()
        {
            var grp = new GroupBox
            {
                Text = "Compra e Preferência de Equipamentos (Quest e Loja)",
                Size = new Size(488, 535),
                Margin = new Padding(4)
            };

            _chkAutoBuyEquip = new CheckBox
            {
                Text = "Auto Compra Equipamentos (não afeta item de missão)",
                Location = new Point(12, 24),
                AutoSize = true
            };

            grp.Controls.Add(new Label { Text = "Lvl base início:", Location = new Point(12, 50), AutoSize = true });
            _txtEquipStartLevel = new TextBox { Location = new Point(98, 47), Width = 48 };

            grp.Controls.Add(new Label { Text = "A cada X lvls:", Location = new Point(156, 50), AutoSize = true });
            _txtEquipEveryXLevels = new TextBox { Location = new Point(236, 47), Width = 48 };

            grp.Controls.Add(new Label { Text = "Locais permitidos / ir comprar itens:", Location = new Point(12, 74), AutoSize = true });
            AddLocationRow(grp, 12, 94, "Local 1:", out _txtItemLocX1, out _txtItemLocZ1);
            AddLocationRow(grp, 12, 120, "Local 2:", out _txtItemLocX2, out _txtItemLocZ2);
            AddLocationRow(grp, 12, 146, "Local 3:", out _txtItemLocX3, out _txtItemLocZ3);

            var lblPrefMode = new Label { Text = "Preferência:", Location = new Point(12, 178), AutoSize = true };
            _cmbEquipPrefMode = new ComboBox
            {
                Location = new Point(92, 175),
                Width = 220,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbEquipPrefMode.Items.AddRange(new object[]
            {
                "Padrão (Auto Detectar)",
                "Customizar"
            });
            _cmbEquipPrefMode.SelectedIndexChanged += (s, e) => OnEquipPreferenceModeChanged();

            _pnlEquipCustomize = new Panel
            {
                Location = new Point(12, 206),
                Size = new Size(463, 316),
                BorderStyle = BorderStyle.FixedSingle
            };

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Armaduras:", Location = new Point(10, 12), AutoSize = true });
            _cmbArmorBuild = new ComboBox { Location = new Point(135, 8), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbArmorBuild.Items.AddRange(new object[] { "Pesado", "Leve", "Mágico" });

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Capacete:", Location = new Point(10, 44), AutoSize = true });
            _cmbHelmetBuild = new ComboBox { Location = new Point(135, 40), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbHelmetBuild.Items.AddRange(new object[] { "Pesado", "Mágico" });

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Colar:", Location = new Point(10, 76), AutoSize = true });
            _cmbNecklaceBuild = new ComboBox { Location = new Point(135, 72), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbNecklaceBuild.Items.AddRange(new object[] { "Pesado", "Leve", "Mágico" });

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Cinto:", Location = new Point(10, 108), AutoSize = true });
            _cmbBeltBuild = new ComboBox { Location = new Point(135, 104), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbBeltBuild.Items.AddRange(new object[] { "Pesado", "Leve", "Mágico" });

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Anéis (AtkF/AtkM):", Location = new Point(10, 140), AutoSize = true });
            _cmbRingBuild = new ComboBox { Location = new Point(135, 136), Width = 140, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbRingBuild.Items.AddRange(new object[] { "Pesado (AtkF)", "Mágico (AtkM)" });

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Arma - Major:", Location = new Point(10, 176), AutoSize = true });
            _cmbWeaponMajorFilter = new ComboBox { Location = new Point(135, 172), Width = 312, DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbWeaponMajorFilter.Items.AddRange(new object[]
            {
                new MajorFilterItem { Label = "Todos (Qualquer Arma)", MajorId = (uint)NpcItemMajor.Any },
                new MajorFilterItem { Label = "Espadas / Lâminas", MajorId = (uint)NpcItemMajor.DualSwords },
                new MajorFilterItem { Label = "Lanças / Estacas", MajorId = (uint)NpcItemMajor.Polearm },
                new MajorFilterItem { Label = "Machados / Marretas", MajorId = (uint)NpcItemMajor.AxeHammer },
                new MajorFilterItem { Label = "Arcos / Bestas / Fundas", MajorId = (uint)NpcItemMajor.Bow },
                new MajorFilterItem { Label = "Punhos / Garras", MajorId = (uint)NpcItemMajor.FistClaw },
                new MajorFilterItem { Label = "Armas Mágicas", MajorId = (uint)NpcItemMajor.MagicWeapon }
            });
            _cmbWeaponMajorFilter.SelectedIndexChanged += (s, e) => PopulateWeaponSpecificList(keepCurrentSelection: false);

            _pnlEquipCustomize.Controls.Add(new Label { Text = "Tipo de Arma:", Location = new Point(10, 210), AutoSize = true });
            _cmbWeaponSpecificFilter = new ComboBox { Location = new Point(135, 206), Width = 312, DropDownStyle = ComboBoxStyle.DropDownList };

            _pnlEquipCustomize.Controls.AddRange(new Control[]
            {
                _cmbArmorBuild, _cmbHelmetBuild,
                _cmbNecklaceBuild, _cmbBeltBuild, _cmbRingBuild,
                _cmbWeaponMajorFilter, _cmbWeaponSpecificFilter
            });

            grp.Controls.AddRange(new Control[]
            {
                _chkAutoBuyEquip,
                _txtEquipStartLevel,
                _txtEquipEveryXLevels,
                lblPrefMode, _cmbEquipPrefMode,
                _pnlEquipCustomize
            });

            return grp;
        }

        private GroupBox BuildSkillsAndRadiusGroup()
        {
            var grp = new GroupBox
            {
                Text = "Compra de Skills, Locais (X, Z) e Raio de Mobs",
                Size = new Size(488, 375),
                Margin = new Padding(4)
            };

            _chkAutoBuySkill = new CheckBox
            {
                Text = "Auto Compra de Skill",
                Location = new Point(12, 24),
                AutoSize = true
            };

            grp.Controls.Add(new Label { Text = "Lvl Início:", Location = new Point(175, 26), AutoSize = true });
            _txtSkillStartLevel = new TextBox { Location = new Point(232, 23), Width = 45 };

            grp.Controls.Add(new Label { Text = "A cada X Lvls:", Location = new Point(288, 26), AutoSize = true });
            _txtSkillEveryXLevels = new TextBox { Location = new Point(372, 23), Width = 45 };

            grp.Controls.Add(new Label { Text = "Locais permitidos / ir comprar skills:", Location = new Point(12, 48), AutoSize = true });
            AddLocationRow(grp, 12, 66, "Local 1:", out _txtSkillLocX1, out _txtSkillLocZ1);
            AddLocationRow(grp, 12, 92, "Local 2:", out _txtSkillLocX2, out _txtSkillLocZ2);
            AddLocationRow(grp, 12, 118, "Local 3:", out _txtSkillLocX3, out _txtSkillLocZ3);

            grp.Controls.Add(new Label { Text = "IDs Skill/Buff Pref. (,):", Location = new Point(12, 148), AutoSize = true });
            _txtPreferredSkillIds = new TextBox { Location = new Point(145, 145), Width = 330 };

            grp.Controls.Add(new Label { Text = "Escolha Compra:", Location = new Point(12, 178), AutoSize = true });
            _cmbSkillBuyChoice = new ComboBox
            {
                Location = new Point(145, 174),
                Width = 330,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbSkillBuyChoice.Items.AddRange(new object[]
            {
                "1 - Todas",
                "2 - Somente as novas",
                "3 - Somente upgrades",
                "4 - Somente upgrade da lista",
                "5 - Somente novas da lista"
            });
            _cmbSkillBuyChoice.SelectedIndexChanged += (s, e) => UpdateSkillChoicePanels();

            _pnlSkillUpgradeList = new Panel
            {
                Location = new Point(12, 204),
                Size = new Size(463, 46),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };
            _pnlSkillUpgradeList.Controls.Add(new Label { Text = "IDs Upgrade (,):", Location = new Point(8, 13), AutoSize = true });
            _txtUpgradeOnlySkillIds = new TextBox { Location = new Point(108, 10), Width = 344 };

            _pnlSkillNewFromList = new Panel
            {
                Location = new Point(12, 204),
                Size = new Size(463, 46),
                BorderStyle = BorderStyle.FixedSingle,
                Visible = false
            };
            _pnlSkillNewFromList.Controls.Add(new Label { Text = "IDs Novas (,):", Location = new Point(8, 13), AutoSize = true });
            _txtNewFromListSkillIds = new TextBox { Location = new Point(108, 10), Width = 344 };

            _chkKeepInMobRadius = new CheckBox
            {
                Text = "Manter no raio (só volta se sair após mob morto)",
                Location = new Point(12, 260),
                AutoSize = true
            };

            grp.Controls.Add(new Label { Text = "Raio (m):", Location = new Point(342, 262), AutoSize = true });
            _txtMobAreaRadius = new TextBox { Location = new Point(400, 259), Width = 75 };

            grp.Controls.AddRange(new Control[]
            {
                _chkAutoBuySkill, _txtSkillStartLevel, _txtSkillEveryXLevels,
                _txtPreferredSkillIds, _cmbSkillBuyChoice,
                _pnlSkillUpgradeList, _pnlSkillNewFromList,
                _chkKeepInMobRadius, _txtMobAreaRadius
            });

            return grp;
        }

        private GroupBox BuildMacrosAndBuffGroup()
        {
            var grp = new GroupBox
            {
                Text = "Macros de Combate, Buff e Leitor de Ícones",
                Size = new Size(488, 375),
                Margin = new Padding(4)
            };

            _chkAutoSkillAttack = new CheckBox
            {
                Text = "Liberar Skills de Ataque",
                Location = new Point(12, 22),
                AutoSize = true
            };

            _chkAutoAttackEnabled = new CheckBox
            {
                Text = "Liberar AutoAtaque (Pesado/Leve)",
                Location = new Point(220, 22),
                AutoSize = true
            };

            grp.Controls.Add(new Label { Text = "Macro Ataque:", Location = new Point(12, 50), AutoSize = true });
            _cmbSoloAttackMacro = new ComboBox
            {
                Location = new Point(112, 46),
                Width = 362,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            _chkAutoBuffByIcon = new CheckBox
            {
                Text = "Liberar Auto Buffar (checa se ícone sumiu)",
                Location = new Point(12, 78),
                AutoSize = true
            };

            grp.Controls.Add(new Label { Text = "Macro Buff:", Location = new Point(12, 106), AutoSize = true });
            _cmbSoloBuffMacro = new ComboBox
            {
                Location = new Point(112, 102),
                Width = 362,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            grp.Controls.Add(new Label { Text = "Skill ID:", Location = new Point(12, 136), AutoSize = true });
            _txtBuffSkillId = new TextBox { Location = new Point(62, 133), Width = 76 };

            grp.Controls.Add(new Label { Text = "Anim (s):", Location = new Point(144, 136), AutoSize = true });
            _txtBuffAnimSec = new TextBox { Location = new Point(198, 133), Width = 46 };

            grp.Controls.Add(new Label { Text = "Icon ID:", Location = new Point(250, 136), AutoSize = true });
            _txtBuffIconIdManual = new TextBox { Location = new Point(298, 133), Width = 64 };

            _btnScanBuffIcon = new Button { Text = "Ler Icon", Location = new Point(368, 131), Size = new Size(106, 26) };
            _btnScanBuffIcon.Click += OnScanBuffIconClick;

            grp.Controls.Add(new Label { Text = "Mapeamento Ícones (Skill <-> Icon):", Location = new Point(12, 166), AutoSize = true });
            _lstBuffIconsPreview = new ListBox
            {
                Location = new Point(12, 186),
                Size = new Size(462, 176)
            };

            grp.Controls.AddRange(new Control[]
            {
                _chkAutoSkillAttack,
                _chkAutoAttackEnabled,
                _cmbSoloAttackMacro,
                _chkAutoBuffByIcon,
                _cmbSoloBuffMacro,
                _txtBuffSkillId,
                _txtBuffAnimSec,
                _txtBuffIconIdManual,
                _btnScanBuffIcon,
                _lstBuffIconsPreview
            });

            return grp;
        }

        private void LoadValuesToUi()
        {
            _suppressEvents = true;
            try
            {
                var solo = _workingConfig.CultivoSolo;
                var pts = _workingConfig.CultivoPoints;
                var eq = solo.EquipPreferences;
                var sk = _workingConfig.CultivoSkills;

                _cmbCharBuild.SelectedIndex = BuildToComboIndex(solo.CharBuild);
                _cmbAttackStyle.SelectedIndex = solo.AttackStyle == CultivoAttackStyle.BothSkillsAndAutoAttack ? 1 : 0;

                _chkPointsEnabled.Checked = pts.Enabled;
                _cmbPointsMode.SelectedIndex = (int)pts.Mode;

                _txtEveryCon.Text = pts.EveryLevelBlock.Con.ToString(CultureInfo.InvariantCulture);
                _txtEveryInt.Text = pts.EveryLevelBlock.Int.ToString(CultureInfo.InvariantCulture);
                _txtEveryStr.Text = pts.EveryLevelBlock.Str.ToString(CultureInfo.InvariantCulture);
                _txtEveryDex.Text = pts.EveryLevelBlock.Dex.ToString(CultureInfo.InvariantCulture);

                _txtOddCon.Text = pts.OddLevelBlock.Con.ToString(CultureInfo.InvariantCulture);
                _txtOddInt.Text = pts.OddLevelBlock.Int.ToString(CultureInfo.InvariantCulture);
                _txtOddStr.Text = pts.OddLevelBlock.Str.ToString(CultureInfo.InvariantCulture);
                _txtOddDex.Text = pts.OddLevelBlock.Dex.ToString(CultureInfo.InvariantCulture);

                _txtEvenCon.Text = pts.EvenLevelBlock.Con.ToString(CultureInfo.InvariantCulture);
                _txtEvenInt.Text = pts.EvenLevelBlock.Int.ToString(CultureInfo.InvariantCulture);
                _txtEvenStr.Text = pts.EvenLevelBlock.Str.ToString(CultureInfo.InvariantCulture);
                _txtEvenDex.Text = pts.EvenLevelBlock.Dex.ToString(CultureInfo.InvariantCulture);

                _txtCustomStartLevel.Text = pts.StartLevel.ToString(CultureInfo.InvariantCulture);
                _txtCustomFirstLevels.Text = pts.FirstCycleLevels.ToString(CultureInfo.InvariantCulture);
                _txtCustomFirstCon.Text = pts.FirstCycleBlock.Con.ToString(CultureInfo.InvariantCulture);
                _txtCustomFirstInt.Text = pts.FirstCycleBlock.Int.ToString(CultureInfo.InvariantCulture);
                _txtCustomFirstStr.Text = pts.FirstCycleBlock.Str.ToString(CultureInfo.InvariantCulture);
                _txtCustomFirstDex.Text = pts.FirstCycleBlock.Dex.ToString(CultureInfo.InvariantCulture);

                _txtCustomSecondLevels.Text = pts.SecondCycleLevels.ToString(CultureInfo.InvariantCulture);
                _txtCustomSecondCon.Text = pts.SecondCycleBlock.Con.ToString(CultureInfo.InvariantCulture);
                _txtCustomSecondInt.Text = pts.SecondCycleBlock.Int.ToString(CultureInfo.InvariantCulture);
                _txtCustomSecondStr.Text = pts.SecondCycleBlock.Str.ToString(CultureInfo.InvariantCulture);
                _txtCustomSecondDex.Text = pts.SecondCycleBlock.Dex.ToString(CultureInfo.InvariantCulture);

                _chkAutoBuyEquip.Checked = eq.AutoBuyEquipEnabled;
                _txtEquipStartLevel.Text = eq.BuyBaseStartLevel.ToString(CultureInfo.InvariantCulture);
                _txtEquipEveryXLevels.Text = eq.BuyEveryXLevels.ToString(CultureInfo.InvariantCulture);

                var itemLocs = eq.AllowedItemLocations ?? new List<CultivoWorldLocation>();
                LoadLocationPair(itemLocs, 0, _txtItemLocX1, _txtItemLocZ1);
                LoadLocationPair(itemLocs, 1, _txtItemLocX2, _txtItemLocZ2);
                LoadLocationPair(itemLocs, 2, _txtItemLocX3, _txtItemLocZ3);

                _cmbEquipPrefMode.SelectedIndex = eq.PreferenceMode == CultivoEquipPreferenceMode.Customize ? 1 : 0;
                ApplyEquipFieldsToUi(eq);

                _chkAutoBuySkill.Checked = sk.Enabled;
                _txtSkillStartLevel.Text = sk.StartLevel.ToString(CultureInfo.InvariantCulture);
                _txtSkillEveryXLevels.Text = sk.EveryXLevels.ToString(CultureInfo.InvariantCulture);

                var skillLocs = sk.AllowedSkillLocations ?? new List<CultivoWorldLocation>();
                LoadLocationPair(skillLocs, 0, _txtSkillLocX1, _txtSkillLocZ1);
                LoadLocationPair(skillLocs, 1, _txtSkillLocX2, _txtSkillLocZ2);
                LoadLocationPair(skillLocs, 2, _txtSkillLocX3, _txtSkillLocZ3);

                _txtPreferredSkillIds.Text = string.Join(", ", sk.PreferredSkillIds ?? new List<uint>());
                _cmbSkillBuyChoice.SelectedIndex = Math.Max(0, Math.Min(4, (int)sk.BuyChoice - 1));
                _txtUpgradeOnlySkillIds.Text = string.Join(", ", sk.UpgradeOnlySkillIds ?? new List<uint>());
                _txtNewFromListSkillIds.Text = string.Join(", ", sk.NewFromListSkillIds ?? new List<uint>());

                _chkKeepInMobRadius.Checked = solo.KeepInMobRadius;
                _txtMobAreaRadius.Text = solo.MobAreaRadius.ToString("0.##", CultureInfo.InvariantCulture);

                _chkAutoSkillAttack.Checked = solo.AutoSkillAttackEnabled;
                _chkAutoAttackEnabled.Checked = _workingConfig.AutoAttackEnabled && solo.CharBuild != CharBuildType.Magic;
                _chkAutoAttackEnabled.Enabled = solo.CharBuild != CharBuildType.Magic;
                _chkAutoBuffByIcon.Checked = solo.AutoBuffByIconEnabled;
                _txtBuffAnimSec.Text = (_workingConfig.BuffIconScanTimeoutSeconds > 0
                    ? Math.Min(_workingConfig.BuffIconScanTimeoutSeconds, 5)
                    : 1.5).ToString("0.##", CultureInfo.InvariantCulture);

                PopulateMacroCombos(
                    string.IsNullOrWhiteSpace(solo.SoloAttackMacroName) ? _workingConfig.BattleMacroName : solo.SoloAttackMacroName,
                    string.IsNullOrWhiteSpace(solo.SoloBuffMacroName) ? _workingConfig.BuffMacroName : solo.SoloBuffMacroName);
                RefreshBuffIconsPreview();
            }
            finally
            {
                _suppressEvents = false;
            }

            UpdatePointsModePanels();
            OnEquipPreferenceModeChanged();
            UpdateSkillChoicePanels();
        }

        private static void LoadLocationPair(IList<CultivoWorldLocation> list, int idx, TextBox tbX, TextBox tbZ)
        {
            var loc = (list != null && idx >= 0 && idx < list.Count && list[idx] != null)
                ? list[idx]
                : new CultivoWorldLocation();

            tbX.Text = loc.X.ToString("0.##", CultureInfo.InvariantCulture);
            tbZ.Text = loc.Z.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void SyncDefaultsFromCharBuild(CharBuildType build)
        {
            _suppressEvents = true;
            try
            {
                bool isMagic = build == CharBuildType.Magic;
                _cmbAttackStyle.SelectedIndex = isMagic ? 0 : 1;
                _chkAutoAttackEnabled.Enabled = !isMagic;
                _chkAutoAttackEnabled.Checked = !isMagic;
                _cmbArmorBuild.SelectedIndex = BuildToComboIndex(build);
                _cmbHelmetBuild.SelectedIndex = isMagic ? 1 : 0;
                _cmbNecklaceBuild.SelectedIndex = BuildToComboIndex(build);
                _cmbBeltBuild.SelectedIndex = BuildToComboIndex(build);
                _cmbRingBuild.SelectedIndex = isMagic ? 1 : 0;
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private async void OnScanBuffIconClick(object sender, EventArgs e)
        {
            var p = _engine.Player;
            if (p == null || p.Base == 0u)
            {
                MessageBox.Show("Player não encontrado ou deslogado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!uint.TryParse((_txtBuffSkillId.Text ?? string.Empty).Trim(), out uint skillId) || skillId == 0u)
            {
                MessageBox.Show("Digite o ID da skill de buff antes de ler o Icon ID.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string animRaw = (_txtBuffAnimSec.Text ?? "0").Trim().Replace(',', '.');
            if (!double.TryParse(animRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double animSec) || animSec < 0)
                animSec = 1.5;

            var alreadyMappedIcons = new HashSet<ushort>(
                (_workingConfig.BuffIconAssociations ?? new List<BuffIconAssociation>())
                    .Where(a => a != null && a.SkillId != skillId)
                    .Select(a => a.IconId)
            );

            _btnScanBuffIcon.Enabled = false;
            string originalText = _btnScanBuffIcon.Text;
            _btnScanBuffIcon.Text = "Executando...";

            ushort? detectedIcon = null;

            try
            {
                p.UseSkillOrBuff(skillId);

                int animDelayMs = (int)Math.Round(animSec * 1000.0);
                if (animDelayMs > 0)
                    await Task.Delay(animDelayMs);

                DateTime graceDeadline = DateTime.UtcNow.AddMilliseconds(1200);
                while (DateTime.UtcNow <= graceDeadline)
                {
                    List<ushort> activeIcons = _engine.GetActiveBuffIconIdsOrdered(p);
                    if (activeIcons.Count > 0)
                    {
                        detectedIcon = ResolveBuffIconFromActiveList(activeIcons, alreadyMappedIcons);
                        if (detectedIcon.HasValue)
                            break;
                    }

                    await Task.Delay(120);
                }
            }
            finally
            {
                if (!IsDisposed)
                {
                    _btnScanBuffIcon.Enabled = true;
                    _btnScanBuffIcon.Text = originalText;
                }
            }

            if (!detectedIcon.HasValue)
            {
                MessageBox.Show(
                    "Não foi possível identificar o Icon ID do buff (verifique se a skill foi executada ou se o ícone já estava mapeado).",
                    "Leitura de Icon",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            _txtBuffIconIdManual.Text = detectedIcon.Value.ToString(CultureInfo.InvariantCulture);

            int existingIndex = (_workingConfig.BuffIconAssociations ?? new List<BuffIconAssociation>())
                .FindIndex(a => a != null && a.SkillId == skillId);

            if (existingIndex >= 0)
                _workingConfig.BuffIconAssociations[existingIndex].IconId = detectedIcon.Value;
            else
                _workingConfig.BuffIconAssociations.Add(new BuffIconAssociation { SkillId = skillId, IconId = detectedIcon.Value });

            RefreshBuffIconsPreview();
        }

        private static ushort? ResolveBuffIconFromActiveList(List<ushort> activeIcons, HashSet<ushort> alreadyMappedIcons)
        {
            if (activeIcons == null || activeIcons.Count == 0)
                return null;

            if (activeIcons.Count == 1)
                return activeIcons[0];

            var remaining = activeIcons
                .Where(icon => !alreadyMappedIcons.Contains(icon))
                .ToList();

            if (remaining.Count == 1)
                return remaining[0];

            if (remaining.Count > 1)
            {
                if (!alreadyMappedIcons.Contains(activeIcons.Last()))
                    return activeIcons.Last();

                if (!alreadyMappedIcons.Contains(activeIcons.First()))
                    return activeIcons.First();

                return remaining[0];
            }

            return null;
        }

        private void ApplyEquipFieldsToUi(CultivoEquipPreferenceSettings eq)
        {
            _cmbArmorBuild.SelectedIndex = BuildToComboIndex(eq.ArmorBuildType);
            _cmbHelmetBuild.SelectedIndex = eq.HelmetBuildType == CharBuildType.Magic ? 1 : 0;
            _cmbNecklaceBuild.SelectedIndex = BuildToComboIndex(eq.NecklaceBuildType);
            _cmbBeltBuild.SelectedIndex = BuildToComboIndex(eq.BeltBuildType);
            _cmbRingBuild.SelectedIndex = eq.RingBuildType == CharBuildType.Magic ? 1 : 0;

            int majorIdx = 0;
            for (int i = 0; i < _cmbWeaponMajorFilter.Items.Count; i++)
            {
                if (_cmbWeaponMajorFilter.Items[i] is MajorFilterItem item && item.MajorId == eq.WeaponCategoryMajor)
                {
                    majorIdx = i;
                    break;
                }
            }
            _cmbWeaponMajorFilter.SelectedIndex = majorIdx;
            PopulateWeaponSpecificList(keepCurrentSelection: false, preferredType: eq.WeaponSpecificType);
        }

        private void OnEquipPreferenceModeChanged()
        {
            bool isCustomize = _cmbEquipPrefMode.SelectedIndex == 1;
            _pnlEquipCustomize.Enabled = isCustomize;
        }

        private void PopulateWeaponSpecificList(bool keepCurrentSelection, string preferredType = null)
        {
            string target = keepCurrentSelection
                ? (_cmbWeaponSpecificFilter.SelectedItem as WeaponOptionItem)?.SpecificType
                : preferredType;

            uint majorId = (_cmbWeaponMajorFilter.SelectedItem as MajorFilterItem)?.MajorId ?? (uint)NpcItemMajor.Any;

            var allWeapons = new List<WeaponOptionItem>
            {
                new WeaponOptionItem { Label = "Espadas duplas", SpecificType = "Espadas duplas" },
                new WeaponOptionItem { Label = "Lâminas duplas", SpecificType = "Lâminas duplas" },
                new WeaponOptionItem { Label = "Lâmina", SpecificType = "Lâmina" },
                new WeaponOptionItem { Label = "Espada", SpecificType = "Espada" },
                new WeaponOptionItem { Label = "Lança justa", SpecificType = "Lança justa" },
                new WeaponOptionItem { Label = "Lança", SpecificType = "Lança" },
                new WeaponOptionItem { Label = "Estaca", SpecificType = "Estaca" },
                new WeaponOptionItem { Label = "Machado longo", SpecificType = "Machado longo" },
                new WeaponOptionItem { Label = "Marreta", SpecificType = "Marreta" },
                new WeaponOptionItem { Label = "Machados duplos", SpecificType = "Machados duplos" },
                new WeaponOptionItem { Label = "Marretas duplas", SpecificType = "Marretas duplas" },
                new WeaponOptionItem { Label = "Punho de ferro", SpecificType = "Punho de ferro" },
                new WeaponOptionItem { Label = "Garra", SpecificType = "Garra" },
                new WeaponOptionItem { Label = "Arco", SpecificType = "Arco" },
                new WeaponOptionItem { Label = "Besta", SpecificType = "Besta" },
                new WeaponOptionItem { Label = "Funda", SpecificType = "Funda" },
                new WeaponOptionItem { Label = "Cetro", SpecificType = "Cetro" },
                new WeaponOptionItem { Label = "Espada mágica", SpecificType = "Espada mágica" },
                new WeaponOptionItem { Label = "Cajado", SpecificType = "Cajado" },
                new WeaponOptionItem { Label = "Roda", SpecificType = "Roda" }
            };

            IEnumerable<WeaponOptionItem> filtered;
            switch ((NpcItemMajor)majorId)
            {
                case NpcItemMajor.DualSwords:
                    filtered = allWeapons.Take(4);
                    break;
                case NpcItemMajor.Polearm:
                    filtered = allWeapons.Skip(4).Take(3);
                    break;
                case NpcItemMajor.AxeHammer:
                    filtered = allWeapons.Skip(7).Take(4);
                    break;
                case NpcItemMajor.FistClaw:
                    filtered = allWeapons.Skip(11).Take(2);
                    break;
                case NpcItemMajor.Bow:
                    filtered = allWeapons.Skip(13).Take(3);
                    break;
                case NpcItemMajor.MagicWeapon:
                    filtered = allWeapons.Skip(16).Take(4);
                    break;
                default:
                    filtered = allWeapons;
                    break;
            }

            _cmbWeaponSpecificFilter.Items.Clear();
            foreach (var w in filtered)
                _cmbWeaponSpecificFilter.Items.Add(w);

            if (_cmbWeaponSpecificFilter.Items.Count > 0)
            {
                int foundIdx = 0;
                if (!string.IsNullOrWhiteSpace(target))
                {
                    for (int i = 0; i < _cmbWeaponSpecificFilter.Items.Count; i++)
                    {
                        if (_cmbWeaponSpecificFilter.Items[i] is WeaponOptionItem opt &&
                            string.Equals(opt.SpecificType, target, StringComparison.OrdinalIgnoreCase))
                        {
                            foundIdx = i;
                            break;
                        }
                    }
                }
                _cmbWeaponSpecificFilter.SelectedIndex = foundIdx;
            }
        }

        private void UpdatePointsModePanels()
        {
            int mode = _cmbPointsMode.SelectedIndex;
            _pnlPointsEveryLevel.Visible = mode == 0;
            _pnlPointsOddEven.Visible = mode == 1;
            _pnlPointsCustomCycle.Visible = mode == 2;
        }

        private void UpdateSkillChoicePanels()
        {
            int idx = _cmbSkillBuyChoice.SelectedIndex;
            _pnlSkillUpgradeList.Visible = idx == 3;
            _pnlSkillNewFromList.Visible = idx == 4;
        }

        private void PopulateMacroCombos(string selectedAttack, string selectedBuff)
        {
            _cmbSoloAttackMacro.Items.Clear();
            _cmbSoloBuffMacro.Items.Clear();

            _cmbSoloAttackMacro.Items.Add(string.Empty);
            _cmbSoloBuffMacro.Items.Add(string.Empty);

            foreach (var macro in _workingConfig.SkillMacros ?? new List<SkillMacroConfig>())
            {
                if (macro == null || string.IsNullOrWhiteSpace(macro.Name))
                    continue;

                _cmbSoloAttackMacro.Items.Add(macro.Name);
                _cmbSoloBuffMacro.Items.Add(macro.Name);
            }

            _cmbSoloAttackMacro.SelectedItem = _cmbSoloAttackMacro.Items.Contains(selectedAttack) ? selectedAttack : string.Empty;
            _cmbSoloBuffMacro.SelectedItem = _cmbSoloBuffMacro.Items.Contains(selectedBuff) ? selectedBuff : string.Empty;
        }

        private void RefreshBuffIconsPreview()
        {
            _lstBuffIconsPreview.Items.Clear();
            foreach (var assoc in _workingConfig.BuffIconAssociations ?? new List<BuffIconAssociation>())
            {
                if (assoc != null && assoc.SkillId != 0u && assoc.IconId != 0)
                    _lstBuffIconsPreview.Items.Add($"Skill {assoc.SkillId} <-> Icon {assoc.IconId}");
            }
        }

        private static int BuildToComboIndex(CharBuildType build)
        {
            switch (build)
            {
                case CharBuildType.Light: return 1;
                case CharBuildType.Magic: return 2;
                default: return 0;
            }
        }

        private static CharBuildType GetSelectedBuild(ComboBox cmb)
        {
            switch (cmb.SelectedIndex)
            {
                case 1: return CharBuildType.Light;
                case 2: return CharBuildType.Magic;
                default: return CharBuildType.Heavy;
            }
        }

        private static uint ParseUIntOrZero(TextBox tb)
        {
            if (tb == null) return 0u;
            return uint.TryParse((tb.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out uint val) ? val : 0u;
        }

        private static int ParseIntOrDefault(TextBox tb, int defVal)
        {
            if (tb == null) return defVal;
            return int.TryParse((tb.Text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int val) ? val : defVal;
        }

        private static float ParseFloatOrZero(TextBox tb)
        {
            if (tb == null) return 0f;
            string raw = (tb.Text ?? string.Empty).Trim().Replace(',', '.');
            return float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out float val) ? val : 0f;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string radiusRaw = (_txtMobAreaRadius.Text ?? "100").Trim().Replace(',', '.');
            if (!float.TryParse(radiusRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out float mobRadius) || mobRadius < 1f)
            {
                MessageBox.Show("Informe um raio válido (>= 1m).", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var solo = _workingConfig.CultivoSolo;
            var pts = _workingConfig.CultivoPoints;
            var eq = solo.EquipPreferences;
            var sk = _workingConfig.CultivoSkills;

            solo.CharBuild = GetSelectedBuild(_cmbCharBuild);
            solo.AttackStyle = solo.CharBuild == CharBuildType.Magic
                ? CultivoAttackStyle.SkillsOnly
                : (_cmbAttackStyle.SelectedIndex == 1
                    ? CultivoAttackStyle.BothSkillsAndAutoAttack
                    : CultivoAttackStyle.SkillsOnly);

            solo.MobAreaRadius = mobRadius;
            solo.KeepInMobRadius = _chkKeepInMobRadius.Checked;
            solo.AutoSkillAttackEnabled = _chkAutoSkillAttack.Checked;
            solo.SoloAttackMacroName = (_cmbSoloAttackMacro.SelectedItem as string) ?? string.Empty;
            solo.AutoBuffByIconEnabled = _chkAutoBuffByIcon.Checked;
            solo.SoloBuffMacroName = (_cmbSoloBuffMacro.SelectedItem as string) ?? string.Empty;

            _workingConfig.AutoAttackEnabled = solo.CharBuild != CharBuildType.Magic && _chkAutoAttackEnabled.Checked;
            if (!string.IsNullOrWhiteSpace(solo.SoloAttackMacroName))
                _workingConfig.BattleMacroName = solo.SoloAttackMacroName;
            if (!string.IsNullOrWhiteSpace(solo.SoloBuffMacroName))
                _workingConfig.BuffMacroName = solo.SoloBuffMacroName;

            pts.Enabled = _chkPointsEnabled.Checked;
            pts.Mode = (CultivoPointsMode)Math.Max(0, Math.Min(2, _cmbPointsMode.SelectedIndex));
            pts.EveryLevelBlock = new CultivoStatBlock
            {
                Con = ParseUIntOrZero(_txtEveryCon),
                Int = ParseUIntOrZero(_txtEveryInt),
                Str = ParseUIntOrZero(_txtEveryStr),
                Dex = ParseUIntOrZero(_txtEveryDex)
            };

            pts.OddLevelBlock = new CultivoStatBlock
            {
                Con = ParseUIntOrZero(_txtOddCon),
                Int = ParseUIntOrZero(_txtOddInt),
                Str = ParseUIntOrZero(_txtOddStr),
                Dex = ParseUIntOrZero(_txtOddDex)
            };
            pts.EvenLevelBlock = new CultivoStatBlock
            {
                Con = ParseUIntOrZero(_txtEvenCon),
                Int = ParseUIntOrZero(_txtEvenInt),
                Str = ParseUIntOrZero(_txtEvenStr),
                Dex = ParseUIntOrZero(_txtEvenDex)
            };

            pts.StartLevel = Math.Max(1, ParseIntOrDefault(_txtCustomStartLevel, 1));
            pts.FirstCycleLevels = Math.Max(1, ParseIntOrDefault(_txtCustomFirstLevels, 2));
            pts.FirstCycleBlock = new CultivoStatBlock
            {
                Con = ParseUIntOrZero(_txtCustomFirstCon),
                Int = ParseUIntOrZero(_txtCustomFirstInt),
                Str = ParseUIntOrZero(_txtCustomFirstStr),
                Dex = ParseUIntOrZero(_txtCustomFirstDex)
            };
            pts.SecondCycleLevels = Math.Max(1, ParseIntOrDefault(_txtCustomSecondLevels, 1));
            pts.SecondCycleBlock = new CultivoStatBlock
            {
                Con = ParseUIntOrZero(_txtCustomSecondCon),
                Int = ParseUIntOrZero(_txtCustomSecondInt),
                Str = ParseUIntOrZero(_txtCustomSecondStr),
                Dex = ParseUIntOrZero(_txtCustomSecondDex)
            };

            eq.AutoBuyEquipEnabled = _chkAutoBuyEquip.Checked;
            eq.BuyBaseStartLevel = Math.Max(1, ParseIntOrDefault(_txtEquipStartLevel, 1));
            eq.BuyEveryXLevels = Math.Max(1, ParseIntOrDefault(_txtEquipEveryXLevels, 1));
            eq.AllowedItemLocations = new List<CultivoWorldLocation>
            {
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtItemLocX1), Z = ParseFloatOrZero(_txtItemLocZ1) },
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtItemLocX2), Z = ParseFloatOrZero(_txtItemLocZ2) },
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtItemLocX3), Z = ParseFloatOrZero(_txtItemLocZ3) }
            };

            eq.PreferenceMode = _cmbEquipPrefMode.SelectedIndex == 1
                ? CultivoEquipPreferenceMode.Customize
                : CultivoEquipPreferenceMode.AutoDetect;
            eq.ArmorBuildType = GetSelectedBuild(_cmbArmorBuild);
            eq.HelmetBuildType = _cmbHelmetBuild.SelectedIndex == 1 ? CharBuildType.Magic : CharBuildType.Heavy;
            eq.NecklaceBuildType = GetSelectedBuild(_cmbNecklaceBuild);
            eq.BeltBuildType = GetSelectedBuild(_cmbBeltBuild);
            eq.RingBuildType = _cmbRingBuild.SelectedIndex == 1 ? CharBuildType.Magic : CharBuildType.Heavy;
            eq.WeaponCategoryMajor = (_cmbWeaponMajorFilter.SelectedItem as MajorFilterItem)?.MajorId ?? (uint)NpcItemMajor.Any;
            eq.WeaponSpecificType = (_cmbWeaponSpecificFilter.SelectedItem as WeaponOptionItem)?.SpecificType ?? string.Empty;

            sk.Enabled = _chkAutoBuySkill.Checked;
            sk.StartLevel = Math.Max(1, ParseIntOrDefault(_txtSkillStartLevel, 1));
            sk.EveryXLevels = Math.Max(1, ParseIntOrDefault(_txtSkillEveryXLevels, 1));
            sk.AllowedSkillLocations = new List<CultivoWorldLocation>
            {
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtSkillLocX1), Z = ParseFloatOrZero(_txtSkillLocZ1) },
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtSkillLocX2), Z = ParseFloatOrZero(_txtSkillLocZ2) },
                new CultivoWorldLocation { X = ParseFloatOrZero(_txtSkillLocX3), Z = ParseFloatOrZero(_txtSkillLocZ3) }
            };
            sk.PreferredSkillIds = SkillMacroConfig.ParseSkillIdsCsv(_txtPreferredSkillIds.Text);
            sk.BuyChoice = (CultivoSkillBuyChoice)(Math.Max(0, Math.Min(4, _cmbSkillBuyChoice.SelectedIndex)) + 1);
            sk.UpgradeOnlySkillIds = SkillMacroConfig.ParseSkillIdsCsv(_txtUpgradeOnlySkillIds.Text);
            sk.AllowedUpdateSkillIds = new List<uint>(sk.UpgradeOnlySkillIds);
            sk.NewFromListSkillIds = SkillMacroConfig.ParseSkillIdsCsv(_txtNewFromListSkillIds.Text);

            if (_engine.Player != null && !string.IsNullOrWhiteSpace(_engine.Player.Name) && !_engine.Player.Name.StartsWith("PID:"))
            {
                _workingConfig.PlayerName = _engine.Player.Name;
                _workingConfig.PlayerId = _engine.Player.Id;
            }

            uint charClass = _engine.Player != null ? _engine.Player.CharClass : 0u;
            _workingConfig.NormalizeCultivoSettings(charClass);
            _configManager.Save(_workingConfig);
            _engine.LoadCharConfig();

            MessageBox.Show("Configuração do Auto Cultivo Solo salva no JSON!", "Salvo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private static CharBotConfig ClonePreservingAll(CharBotConfig src, uint charClass)
        {
            var copy = new CharBotConfig
            {
                PlayerName = src.PlayerName,
                PlayerId = src.PlayerId,
                Mode = src.Mode,
                Role = src.Role,
                LeaderPlayerId = src.LeaderPlayerId,
                AutoAttackEnabled = src.AutoAttackEnabled,
                SkillMacros = (src.SkillMacros ?? new List<SkillMacroConfig>())
                    .Select(m => new SkillMacroConfig
                    {
                        Name = m.Name,
                        SkillIds = new List<uint>(m.SkillIds ?? new List<uint>())
                    })
                    .ToList(),
                BattleMacroName = src.BattleMacroName,
                BuffMacroName = src.BuffMacroName,
                FarmX = src.FarmX,
                FarmZ = src.FarmZ,
                StayRadius = src.StayRadius,
                KeepInRadius = src.KeepInRadius,
                FlyAltitude = src.FlyAltitude,
                AllowedMobIds = new List<uint>(src.AllowedMobIds ?? new List<uint>()),
                PickupCoins = src.PickupCoins,
                LootMode = src.LootMode,
                AllowedItemIds = new List<uint>(src.AllowedItemIds ?? new List<uint>()),
                BuffIconScanTimeoutSeconds = src.BuffIconScanTimeoutSeconds,
                BuffIconAssociations = (src.BuffIconAssociations ?? new List<BuffIconAssociation>())
                    .Select(a => new BuffIconAssociation
                    {
                        SkillId = a.SkillId,
                        IconId = a.IconId
                    })
                    .ToList(),
                CollectRadius = src.CollectRadius,
                AutoLoot = src.AutoLoot,
                AutoBuff = src.AutoBuff,
                CultivoAttackModeType = src.CultivoAttackModeType,
                CultivoIgnoredQuestRules = new List<string>(src.CultivoIgnoredQuestRules ?? new List<string>()),
                CultivoSolo = (src.CultivoSolo ?? CultivoCharPresets.BuildPresetForChar(null)).Clone(),
                CultivoPoints = (src.CultivoPoints ?? new CultivoPointsSettings()).Clone(),
                CultivoSkills = (src.CultivoSkills ?? new CultivoSkillSettings()).Clone(),
                CultivoGroup = src.CultivoGroup
            };

            copy.NormalizeCultivoSettings(charClass);
            return copy;
        }
    }
}