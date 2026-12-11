using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Full_Bot
{
    public class AutoFarmConfigForm : Form
    {
        private readonly BotEngine _engine;
        private readonly CharConfigManager _configManager;
        private readonly CharBotConfig _workingConfig;

        // Auto Ataque
        private ComboBox _cmbAutoAttack;

        // Macros de Skills
        private TextBox _txtMacroName;
        private TextBox _txtMacroSkillIds;
        private ListBox _lstMacros;
        private ComboBox _cmbBattleMacro;
        private ComboBox _cmbBuffMacro;

        // Local do Farm e Raio
        private TextBox _txtFarmX;
        private TextBox _txtFarmZ;
        private TextBox _txtFlyAltitude;
        private TextBox _txtStayRadius;
        private CheckBox _chkKeepInRadius;
        private Label _lblDisplayCoordPreview;

        // Mobs permitidos (mob_id)
        private TextBox _txtMobTemplateId;
        private ListBox _lstAllowedMobs;

        // Drops (Moedas + Modo de Coleta + Itens permitidos)
        private ComboBox _cmbPickupCoins;
        private ComboBox _cmbLootMode;
        private TextBox _txtAllowedItemId;
        private ListBox _lstAllowedItems;

        // Associação Buff SkillId <-> IconId com execução da skill + tempo de animação
        private TextBox _txtBuffSkillId;
        private TextBox _txtBuffAnimSec;
        private TextBox _txtBuffIconIdManual;
        private ListBox _lstBuffIcons;
        private Button _btnScanBuffIcon;

        public AutoFarmConfigForm(BotEngine engine, CharConfigManager configManager = null)
        {
            _engine = engine ?? throw new ArgumentNullException(nameof(engine));
            _configManager = configManager ?? new CharConfigManager();

            var sourceCfg = _engine.CharConfig ?? _configManager.LoadOrCreate(_engine.Player);
            sourceCfg.Normalize();
            _workingConfig = CloneConfig(sourceCfg);

            string charTitle = string.IsNullOrWhiteSpace(_workingConfig.PlayerName)
                ? "Personagem"
                : _workingConfig.PlayerName;

            Text = $"Configuração Auto Farm - {charTitle}";
            Size = new Size(920, 750);
            MinimumSize = new Size(860, 690);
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

            var scrollPanel = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true
            };

            var content = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                Width = 860,
                Padding = new Padding(4)
            };
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            content.Controls.Add(BuildCombatAndMacrosGroup(), 0, 0);
            content.Controls.Add(BuildLocationAndMobsGroup(), 1, 0);
            content.Controls.Add(BuildLootGroup(), 0, 1);
            content.Controls.Add(BuildBuffIconsGroup(), 1, 1);

            scrollPanel.Controls.Add(content);
            root.Controls.Add(scrollPanel, 0, 0);

            var bottomBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoSize = true,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0, 8, 4, 0)
            };

            var btnSave = new Button
            {
                Text = "Salvar Configuração",
                Size = new Size(170, 36),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnSave.Click += OnSaveClick;

            bottomBar.Controls.Add(btnSave);
            root.Controls.Add(bottomBar, 0, 1);

            Controls.Add(root);
        }

        private GroupBox BuildCombatAndMacrosGroup()
        {
            var grp = new GroupBox
            {
                Text = "Combate e Macros de Skills",
                Size = new Size(415, 295),
                Margin = new Padding(4)
            };

            var lblAtk = new Label { Text = "Auto Ataque:", Location = new Point(12, 28), AutoSize = true };
            _cmbAutoAttack = new ComboBox
            {
                Location = new Point(120, 24),
                Width = 140,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbAutoAttack.Items.AddRange(new object[] { "Ativado", "Desativado" });

            var lblMacroName = new Label { Text = "Nome Macro:", Location = new Point(12, 60), AutoSize = true };
            _txtMacroName = new TextBox { Location = new Point(120, 57), Width = 140 };

            var lblMacroIds = new Label { Text = "Skills (IDs ,):", Location = new Point(12, 88), AutoSize = true };
            _txtMacroSkillIds = new TextBox { Location = new Point(120, 85), Width = 280 };

            var btnAddMacro = new Button { Text = "Adicionar", Location = new Point(120, 114), Size = new Size(88, 26) };
            btnAddMacro.Click += OnAddMacroClick;

            var btnEditMacro = new Button { Text = "Editar", Location = new Point(214, 114), Size = new Size(88, 26) };
            btnEditMacro.Click += OnEditMacroClick;

            var btnDelMacro = new Button { Text = "Remover", Location = new Point(308, 114), Size = new Size(92, 26) };
            btnDelMacro.Click += OnRemoveMacroClick;

            _lstMacros = new ListBox { Location = new Point(12, 146), Size = new Size(388, 72) };
            _lstMacros.SelectedIndexChanged += (s, e) => OnMacroListSelectionChanged();

            var lblBattleMacro = new Label { Text = "Macro Batalha:", Location = new Point(12, 226), AutoSize = true };
            _cmbBattleMacro = new ComboBox
            {
                Location = new Point(120, 223),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var lblBuffMacro = new Label { Text = "Macro Buffs:", Location = new Point(12, 256), AutoSize = true };
            _cmbBuffMacro = new ComboBox
            {
                Location = new Point(120, 253),
                Width = 280,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            grp.Controls.AddRange(new Control[]
            {
                lblAtk, _cmbAutoAttack,
                lblMacroName, _txtMacroName,
                lblMacroIds, _txtMacroSkillIds,
                btnAddMacro, btnEditMacro, btnDelMacro,
                _lstMacros,
                lblBattleMacro, _cmbBattleMacro,
                lblBuffMacro, _cmbBuffMacro
            });

            return grp;
        }

        private GroupBox BuildLocationAndMobsGroup()
        {
            var grp = new GroupBox
            {
                Text = "Local do Farm e Mobs Permitidos (mob_id)",
                Size = new Size(415, 295),
                Margin = new Padding(4)
            };

            var lblX = new Label { Text = "Pos X:", Location = new Point(12, 28), AutoSize = true };
            _txtFarmX = new TextBox { Location = new Point(55, 25), Width = 85 };

            var lblZ = new Label { Text = "Pos Z:", Location = new Point(148, 28), AutoSize = true };
            _txtFarmZ = new TextBox { Location = new Point(190, 25), Width = 85 };

            _txtFarmX.TextChanged += (s, e) => UpdateDisplayCoordPreview();
            _txtFarmZ.TextChanged += (s, e) => UpdateDisplayCoordPreview();

            var btnCapturePos = new Button { Text = "Capturar Pos", Location = new Point(282, 24), Size = new Size(118, 26) };
            btnCapturePos.Click += OnCapturePositionClick;

            var lblRadius = new Label { Text = "Raio:", Location = new Point(12, 60), AutoSize = true };
            _txtStayRadius = new TextBox { Location = new Point(55, 57), Width = 52 };

            var lblAlt = new Label { Text = "Alt:", Location = new Point(113, 60), AutoSize = true };
            _txtFlyAltitude = new TextBox { Location = new Point(140, 57), Width = 40 };

            _chkKeepInRadius = new CheckBox
            {
                Text = "Manter no raio",
                Location = new Point(188, 58),
                AutoSize = true
            };

            _lblDisplayCoordPreview = new Label
            {
                Text = "Ref: -",
                Location = new Point(305, 60),
                AutoSize = true,
                ForeColor = Color.DimGray
            };

            var lblMobId = new Label { Text = "Mob ID (tipo):", Location = new Point(12, 92), AutoSize = true };
            _txtMobTemplateId = new TextBox { Location = new Point(100, 89), Width = 100 };

            var btnAddMob = new Button { Text = "Add ID", Location = new Point(206, 88), Size = new Size(64, 26) };
            btnAddMob.Click += OnAddMobIdClick;

            var btnCaptureTargetMob = new Button { Text = "Add Target", Location = new Point(276, 88), Size = new Size(124, 26) };
            btnCaptureTargetMob.Click += OnAddCurrentTargetMobIdClick;

            _lstAllowedMobs = new ListBox { Location = new Point(12, 122), Size = new Size(388, 128) };

            var btnRemoveMob = new Button { Text = "Remover Mob Selecionado", Location = new Point(12, 256), Size = new Size(200, 28) };
            btnRemoveMob.Click += OnRemoveMobIdClick;

            grp.Controls.AddRange(new Control[]
            {
                lblX, _txtFarmX,
                lblZ, _txtFarmZ,
                btnCapturePos,
                lblRadius, _txtStayRadius,
                lblAlt, _txtFlyAltitude,
                _chkKeepInRadius,
                _lblDisplayCoordPreview,
                lblMobId, _txtMobTemplateId,
                btnAddMob, btnCaptureTargetMob,
                _lstAllowedMobs,
                btnRemoveMob
            });

            return grp;
        }

        private GroupBox BuildLootGroup()
        {
            var grp = new GroupBox
            {
                Text = "Coleta de Drops (Moedas e Itens)",
                Size = new Size(415, 265),
                Margin = new Padding(4)
            };

            var lblCoins = new Label { Text = "Pegar Moedas:", Location = new Point(12, 28), AutoSize = true };
            _cmbPickupCoins = new ComboBox
            {
                Location = new Point(120, 24),
                Width = 110,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbPickupCoins.Items.AddRange(new object[] { "Sim", "Não" });

            var lblLootMode = new Label { Text = "Filtro:", Location = new Point(236, 28), AutoSize = true };
            _cmbLootMode = new ComboBox
            {
                Location = new Point(272, 24),
                Width = 128,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbLootMode.Items.AddRange(new object[]
            {
                "Tudo (exceto matts)",
                "Somente moedas e da lista",
                "Somente da lista"
            });

            var lblItemId = new Label { Text = "Item ID:", Location = new Point(12, 62), AutoSize = true };
            _txtAllowedItemId = new TextBox { Location = new Point(120, 59), Width = 140 };

            var btnAddItem = new Button { Text = "Adicionar", Location = new Point(268, 58), Size = new Size(132, 26) };
            btnAddItem.Click += OnAddItemIdClick;

            _lstAllowedItems = new ListBox { Location = new Point(12, 92), Size = new Size(388, 124) };

            var btnRemoveItem = new Button { Text = "Remover Item", Location = new Point(12, 224), Size = new Size(140, 28) };
            btnRemoveItem.Click += OnRemoveItemIdClick;

            grp.Controls.AddRange(new Control[]
            {
                lblCoins, _cmbPickupCoins,
                lblLootMode, _cmbLootMode,
                lblItemId, _txtAllowedItemId,
                btnAddItem,
                _lstAllowedItems,
                btnRemoveItem
            });

            return grp;
        }

        private GroupBox BuildBuffIconsGroup()
        {
            var grp = new GroupBox
            {
                Text = "Associação Skill Buff <-> Icon ID",
                Size = new Size(415, 265),
                Margin = new Padding(4)
            };

            var lblSkill = new Label { Text = "Skill ID:", Location = new Point(12, 28), AutoSize = true };
            _txtBuffSkillId = new TextBox { Location = new Point(66, 25), Width = 78 };

            var lblAnim = new Label { Text = "Anim (s):", Location = new Point(150, 28), AutoSize = true };
            _txtBuffAnimSec = new TextBox { Location = new Point(206, 25), Width = 48 };

            _btnScanBuffIcon = new Button { Text = "Ler Icon", Location = new Point(262, 24), Size = new Size(138, 26) };
            _btnScanBuffIcon.Click += OnScanBuffIconClick;

            var lblIconManual = new Label { Text = "Icon ID:", Location = new Point(12, 60), AutoSize = true };
            _txtBuffIconIdManual = new TextBox { Location = new Point(66, 57), Width = 78 };

            var btnAddAssoc = new Button { Text = "Adicionar", Location = new Point(150, 56), Size = new Size(80, 26) };
            btnAddAssoc.Click += OnAddOrUpdateBuffAssocClick;

            var btnEditAssoc = new Button { Text = "Editar", Location = new Point(235, 56), Size = new Size(78, 26) };
            btnEditAssoc.Click += OnEditBuffAssocClick;

            var btnDelAssoc = new Button { Text = "Remover", Location = new Point(318, 56), Size = new Size(82, 26) };
            btnDelAssoc.Click += OnRemoveBuffAssocClick;

            _lstBuffIcons = new ListBox { Location = new Point(12, 92), Size = new Size(388, 160) };
            _lstBuffIcons.SelectedIndexChanged += (s, e) => OnBuffAssocSelectionChanged();

            grp.Controls.AddRange(new Control[]
            {
                lblSkill, _txtBuffSkillId,
                lblAnim, _txtBuffAnimSec,
                _btnScanBuffIcon,
                lblIconManual, _txtBuffIconIdManual,
                btnAddAssoc, btnEditAssoc, btnDelAssoc,
                _lstBuffIcons
            });

            return grp;
        }

        private void LoadValuesToUi()
        {
            _cmbAutoAttack.SelectedIndex = _workingConfig.AutoAttackEnabled ? 0 : 1;
            _cmbPickupCoins.SelectedIndex = _workingConfig.PickupCoins ? 0 : 1;

            if (_workingConfig.LootMode == LootPickupMode.CoinsAndAllowedList)
                _cmbLootMode.SelectedIndex = 1;
            else if (_workingConfig.LootMode == LootPickupMode.AllowedListOnly)
                _cmbLootMode.SelectedIndex = 2;
            else
                _cmbLootMode.SelectedIndex = 0;

            _txtFarmX.Text = _workingConfig.FarmX.ToString("0.##", CultureInfo.InvariantCulture);
            _txtFarmZ.Text = _workingConfig.FarmZ.ToString("0.##", CultureInfo.InvariantCulture);
            _txtFlyAltitude.Text = _workingConfig.FlyAltitude.ToString(CultureInfo.InvariantCulture);
            _txtStayRadius.Text = _workingConfig.StayRadius.ToString("0.##", CultureInfo.InvariantCulture);
            _chkKeepInRadius.Checked = _workingConfig.KeepInRadius;
            _txtBuffAnimSec.Text = (_workingConfig.BuffIconScanTimeoutSeconds > 0
                ? Math.Min(_workingConfig.BuffIconScanTimeoutSeconds, 5)
                : 1.5).ToString("0.##", CultureInfo.InvariantCulture);

            UpdateDisplayCoordPreview();
            RefreshMacrosUi();
            RefreshMobsUi();
            RefreshItemsUi();
            RefreshBuffIconsUi();
        }

        private void UpdateDisplayCoordPreview()
        {
            if (float.TryParse((_txtFarmX.Text ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float rx) &&
                float.TryParse((_txtFarmZ.Text ?? string.Empty).Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float rz))
            {
                _lblDisplayCoordPreview.Text = $"Ref: ({PlayerCore.ToDisplayX(rx):F1}, {PlayerCore.ToDisplayZ(rz):F1})";
            }
            else
            {
                _lblDisplayCoordPreview.Text = "Ref: -";
            }
        }

        private void RefreshMacrosUi()
        {
            string prevBattle = _cmbBattleMacro.SelectedItem as string ?? _workingConfig.BattleMacroName;
            string prevBuff = _cmbBuffMacro.SelectedItem as string ?? _workingConfig.BuffMacroName;

            _lstMacros.Items.Clear();
            _cmbBattleMacro.Items.Clear();
            _cmbBuffMacro.Items.Clear();

            _cmbBattleMacro.Items.Add(string.Empty);
            _cmbBuffMacro.Items.Add(string.Empty);

            foreach (var macro in _workingConfig.SkillMacros)
            {
                _lstMacros.Items.Add($"{macro.Name}: [{macro.FormatSkillIdsCsv()}]");
                _cmbBattleMacro.Items.Add(macro.Name);
                _cmbBuffMacro.Items.Add(macro.Name);
            }

            _cmbBattleMacro.SelectedItem = _cmbBattleMacro.Items.Contains(prevBattle) ? prevBattle : string.Empty;
            _cmbBuffMacro.SelectedItem = _cmbBuffMacro.Items.Contains(prevBuff) ? prevBuff : string.Empty;
        }

        private void RefreshMobsUi()
        {
            _lstAllowedMobs.Items.Clear();
            foreach (uint mobId in _workingConfig.AllowedMobIds)
                _lstAllowedMobs.Items.Add(mobId);
        }

        private void RefreshItemsUi()
        {
            _lstAllowedItems.Items.Clear();
            foreach (uint itemId in _workingConfig.AllowedItemIds)
                _lstAllowedItems.Items.Add(itemId);
        }

        private void RefreshBuffIconsUi()
        {
            _lstBuffIcons.Items.Clear();
            foreach (var assoc in _workingConfig.BuffIconAssociations)
                _lstBuffIcons.Items.Add($"Skill {assoc.SkillId} -> Icon {assoc.IconId}");
        }

        private void OnMacroListSelectionChanged()
        {
            int idx = _lstMacros.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.SkillMacros.Count)
                return;

            var macro = _workingConfig.SkillMacros[idx];
            _txtMacroName.Text = macro.Name;
            _txtMacroSkillIds.Text = macro.FormatSkillIdsCsv();
        }

        private void OnAddMacroClick(object sender, EventArgs e)
        {
            string name = (_txtMacroName.Text ?? string.Empty).Trim();
            var ids = SkillMacroConfig.ParseSkillIdsCsv(_txtMacroSkillIds.Text);

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Informe o nome do macro.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (ids.Count == 0)
            {
                MessageBox.Show("Informe ao menos um ID de skill válido separado por vírgula.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var existing = _workingConfig.SkillMacros.FirstOrDefault(m =>
                string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));

            if (existing != null)
            {
                existing.SkillIds = ids;
            }
            else
            {
                _workingConfig.SkillMacros.Add(new SkillMacroConfig { Name = name, SkillIds = ids });
            }

            RefreshMacrosUi();
        }

        private void OnEditMacroClick(object sender, EventArgs e)
        {
            int idx = _lstMacros.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.SkillMacros.Count)
                return;

            string name = (_txtMacroName.Text ?? string.Empty).Trim();
            var ids = SkillMacroConfig.ParseSkillIdsCsv(_txtMacroSkillIds.Text);

            if (string.IsNullOrWhiteSpace(name) || ids.Count == 0)
            {
                MessageBox.Show("Preencha nome e IDs de skill válidos para editar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _workingConfig.SkillMacros[idx].Name = name;
            _workingConfig.SkillMacros[idx].SkillIds = ids;
            RefreshMacrosUi();
        }

        private void OnRemoveMacroClick(object sender, EventArgs e)
        {
            int idx = _lstMacros.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.SkillMacros.Count)
                return;

            _workingConfig.SkillMacros.RemoveAt(idx);
            _txtMacroName.Clear();
            _txtMacroSkillIds.Clear();
            RefreshMacrosUi();
        }

        private void OnCapturePositionClick(object sender, EventArgs e)
        {
            var p = _engine.Player;
            if (p == null || p.Base == 0u)
            {
                MessageBox.Show("Player não encontrado ou deslogado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _txtFarmX.Text = p.X.ToString("0.##", CultureInfo.InvariantCulture);
            _txtFarmZ.Text = p.Z.ToString("0.##", CultureInfo.InvariantCulture);
            UpdateDisplayCoordPreview();
        }

        private void OnAddMobIdClick(object sender, EventArgs e)
        {
            if (!uint.TryParse((_txtMobTemplateId.Text ?? string.Empty).Trim(), out uint mobId) || mobId == 0u)
            {
                MessageBox.Show("Informe um mob_id válido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_workingConfig.AllowedMobIds.Contains(mobId))
            {
                _workingConfig.AllowedMobIds.Add(mobId);
                RefreshMobsUi();
            }
            _txtMobTemplateId.Clear();
        }

        private void OnAddCurrentTargetMobIdClick(object sender, EventArgs e)
        {
            var p = _engine.Player;
            if (p == null || p.Base == 0u)
            {
                MessageBox.Show("Player não encontrado ou deslogado.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            uint targetServerId = p.TargetId;
            if (targetServerId == 0u)
            {
                MessageBox.Show("Nenhum alvo selecionado no player.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var targetEntity = p.GetNearbyMobs().FirstOrDefault(m => m != null && m.ServerId == targetServerId);
            if (targetEntity == null || targetEntity.TemplateId == 0u)
            {
                MessageBox.Show("Não foi possível obter o mob_id (TemplateId) do alvo atual.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            uint templateMobId = targetEntity.TemplateId;
            if (!_workingConfig.AllowedMobIds.Contains(templateMobId))
            {
                _workingConfig.AllowedMobIds.Add(templateMobId);
                RefreshMobsUi();
            }
        }

        private void OnRemoveMobIdClick(object sender, EventArgs e)
        {
            int idx = _lstAllowedMobs.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.AllowedMobIds.Count)
                return;

            _workingConfig.AllowedMobIds.RemoveAt(idx);
            RefreshMobsUi();
        }

        private void OnAddItemIdClick(object sender, EventArgs e)
        {
            if (!uint.TryParse((_txtAllowedItemId.Text ?? string.Empty).Trim(), out uint itemId) || itemId == 0u)
            {
                MessageBox.Show("Informe um ID de item válido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!_workingConfig.AllowedItemIds.Contains(itemId))
            {
                _workingConfig.AllowedItemIds.Add(itemId);
                RefreshItemsUi();
            }
            _txtAllowedItemId.Clear();
        }

        private void OnRemoveItemIdClick(object sender, EventArgs e)
        {
            int idx = _lstAllowedItems.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.AllowedItemIds.Count)
                return;

            _workingConfig.AllowedItemIds.RemoveAt(idx);
            RefreshItemsUi();
        }

        private void OnBuffAssocSelectionChanged()
        {
            int idx = _lstBuffIcons.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.BuffIconAssociations.Count)
                return;

            var assoc = _workingConfig.BuffIconAssociations[idx];
            _txtBuffSkillId.Text = assoc.SkillId.ToString(CultureInfo.InvariantCulture);
            _txtBuffIconIdManual.Text = assoc.IconId.ToString(CultureInfo.InvariantCulture);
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
                _workingConfig.BuffIconAssociations
                    .Where(a => a.SkillId != skillId)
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

            int existingIndex = _workingConfig.BuffIconAssociations.FindIndex(a => a.SkillId == skillId);
            AddOrUpdateBuffAssociation(skillId, detectedIcon.Value, editingIndex: existingIndex);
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

        private void OnAddOrUpdateBuffAssocClick(object sender, EventArgs e)
        {
            if (!TryReadSkillAndIcon(out uint skillId, out ushort iconId))
                return;

            int existingIndex = _workingConfig.BuffIconAssociations.FindIndex(a => a.SkillId == skillId);
            AddOrUpdateBuffAssociation(skillId, iconId, editingIndex: existingIndex);
        }

        private void OnEditBuffAssocClick(object sender, EventArgs e)
        {
            int idx = _lstBuffIcons.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.BuffIconAssociations.Count)
                return;

            if (!TryReadSkillAndIcon(out uint skillId, out ushort iconId))
                return;

            AddOrUpdateBuffAssociation(skillId, iconId, editingIndex: idx);
        }

        private void OnRemoveBuffAssocClick(object sender, EventArgs e)
        {
            int idx = _lstBuffIcons.SelectedIndex;
            if (idx < 0 || idx >= _workingConfig.BuffIconAssociations.Count)
                return;

            _workingConfig.BuffIconAssociations.RemoveAt(idx);
            RefreshBuffIconsUi();
        }

        private bool TryReadSkillAndIcon(out uint skillId, out ushort iconId)
        {
            iconId = 0;
            if (!uint.TryParse((_txtBuffSkillId.Text ?? string.Empty).Trim(), out skillId) || skillId == 0u)
            {
                MessageBox.Show("Informe um ID de skill de buff válido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!ushort.TryParse((_txtBuffIconIdManual.Text ?? string.Empty).Trim(), out iconId) || iconId == 0)
            {
                MessageBox.Show("Informe um Icon ID válido.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void AddOrUpdateBuffAssociation(uint skillId, ushort iconId, int editingIndex)
        {
            for (int i = 0; i < _workingConfig.BuffIconAssociations.Count; i++)
            {
                if (i == editingIndex)
                    continue;

                var item = _workingConfig.BuffIconAssociations[i];
                if (item.SkillId == skillId)
                {
                    MessageBox.Show($"A Skill {skillId} já está associada ao Icon {item.IconId}.", "Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (item.IconId == iconId)
                {
                    MessageBox.Show($"O Icon {iconId} já está associado à Skill {item.SkillId}.", "Duplicado", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (editingIndex >= 0 && editingIndex < _workingConfig.BuffIconAssociations.Count)
            {
                _workingConfig.BuffIconAssociations[editingIndex].SkillId = skillId;
                _workingConfig.BuffIconAssociations[editingIndex].IconId = iconId;
            }
            else
            {
                _workingConfig.BuffIconAssociations.Add(new BuffIconAssociation
                {
                    SkillId = skillId,
                    IconId = iconId
                });
            }

            RefreshBuffIconsUi();
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string rawX = (_txtFarmX.Text ?? string.Empty).Trim().Replace(',', '.');
            string rawZ = (_txtFarmZ.Text ?? string.Empty).Trim().Replace(',', '.');
            string rawRadius = (_txtStayRadius.Text ?? string.Empty).Trim().Replace(',', '.');
            string rawAlt = (_txtFlyAltitude.Text ?? string.Empty).Trim();

            if (!float.TryParse(rawX, NumberStyles.Float, CultureInfo.InvariantCulture, out float farmX) ||
                !float.TryParse(rawZ, NumberStyles.Float, CultureInfo.InvariantCulture, out float farmZ) ||
                !float.TryParse(rawRadius, NumberStyles.Float, CultureInfo.InvariantCulture, out float stayRadius) ||
                !int.TryParse(rawAlt, NumberStyles.Integer, CultureInfo.InvariantCulture, out int flyAltitude))
            {
                MessageBox.Show("Verifique os valores numéricos de Pos X, Pos Z e Raio.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (stayRadius < 1f)
            {
                MessageBox.Show("O Raio deve ser maior ou igual a 1.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (flyAltitude < 0 || flyAltitude > 69)
            {
                MessageBox.Show("A Altitude deve ficar entre 0 e 69.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            _workingConfig.AutoAttackEnabled = _cmbAutoAttack.SelectedIndex == 0;
            _workingConfig.PickupCoins = _cmbPickupCoins.SelectedIndex == 0;

            if (_cmbLootMode.SelectedIndex == 1)
                _workingConfig.LootMode = LootPickupMode.CoinsAndAllowedList;
            else if (_cmbLootMode.SelectedIndex == 2)
                _workingConfig.LootMode = LootPickupMode.AllowedListOnly;
            else
                _workingConfig.LootMode = LootPickupMode.AllExceptUnlistedMatts;

            _workingConfig.FarmX = farmX;
            _workingConfig.FarmZ = farmZ;
            _workingConfig.StayRadius = stayRadius;
            _workingConfig.FlyAltitude = flyAltitude;
            _workingConfig.KeepInRadius = _chkKeepInRadius.Checked;
            _workingConfig.BattleMacroName = (_cmbBattleMacro.SelectedItem as string) ?? string.Empty;
            _workingConfig.BuffMacroName = (_cmbBuffMacro.SelectedItem as string) ?? string.Empty;

            if (_engine.Player != null && !string.IsNullOrWhiteSpace(_engine.Player.Name) && !_engine.Player.Name.StartsWith("PID:"))
            {
                _workingConfig.PlayerName = _engine.Player.Name;
                _workingConfig.PlayerId = _engine.Player.Id;
            }

            PreserveExistingJsonFieldsIfUnchanged(_workingConfig);
            _workingConfig.Normalize();
            _configManager.Save(_workingConfig);
            _engine.LoadCharConfig();

            MessageBox.Show("Configuração do Auto Farm salva com sucesso!", "Salvo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }

        private void PreserveExistingJsonFieldsIfUnchanged(CharBotConfig target)
        {
            if (target == null || _configManager == null)
                return;

            string filePath = _configManager.GetConfigFilePath(target.PlayerName);
            if (!File.Exists(filePath))
                return;

            try
            {
                string json = File.ReadAllText(filePath);
                var diskCfg = JsonSerializer.Deserialize<CharBotConfig>(
                    json,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true,
                        Converters = { new JsonStringEnumConverter() }
                    });

                if (diskCfg == null)
                    return;

                var defaults = new CharBotConfig();
                var props = typeof(CharBotConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance);

                foreach (var prop in props)
                {
                    if (!prop.CanRead || !prop.CanWrite || prop.GetIndexParameters().Length > 0)
                        continue;

                    object currentVal = prop.GetValue(target, null);
                    object defaultVal = prop.GetValue(defaults, null);
                    object diskVal = prop.GetValue(diskCfg, null);

                    if (diskVal != null && Equals(currentVal, defaultVal) && !Equals(diskVal, defaultVal))
                        prop.SetValue(target, ClonePropertyValue(diskVal), null);
                }
            }
            catch
            {
                // Mantém o fluxo seguro mesmo se houver diferença de esquema no JSON
            }
        }

        private static CharBotConfig CloneConfig(CharBotConfig src)
        {
            if (src == null)
                return new CharBotConfig();

            var dst = new CharBotConfig();
            var props = typeof(CharBotConfig).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            foreach (var prop in props)
            {
                if (!prop.CanRead || !prop.CanWrite || prop.GetIndexParameters().Length > 0)
                    continue;

                object val = prop.GetValue(src, null);
                prop.SetValue(dst, ClonePropertyValue(val), null);
            }

            return dst;
        }

        private static object ClonePropertyValue(object val)
        {
            if (val == null)
                return null;

            Type t = val.GetType();
            if (t.IsPrimitive || t.IsEnum || val is string || val is decimal)
                return val;

            if (val is List<SkillMacroConfig> macros)
            {
                return macros
                    .Where(m => m != null)
                    .Select(m => new SkillMacroConfig
                    {
                        Name = m.Name,
                        SkillIds = new List<uint>(m.SkillIds ?? new List<uint>())
                    })
                    .ToList();
            }

            if (val is List<BuffIconAssociation> assocs)
            {
                return assocs
                    .Where(a => a != null)
                    .Select(a => new BuffIconAssociation
                    {
                        SkillId = a.SkillId,
                        IconId = a.IconId
                    })
                    .ToList();
            }

            if (val is List<uint> uintList)
                return new List<uint>(uintList);

            if (val is List<int> intList)
                return new List<int>(intList);

            if (val is List<string> strList)
                return new List<string>(strList);

            if (val is ICloneable cloneable)
                return cloneable.Clone();

            if (t.IsClass && t.Namespace != null && !t.Namespace.StartsWith("System", StringComparison.Ordinal))
            {
                var ctor = t.GetConstructor(Type.EmptyTypes);
                if (ctor != null)
                {
                    object subCopy = ctor.Invoke(null);
                    foreach (var subProp in t.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (subProp.CanRead && subProp.CanWrite && subProp.GetIndexParameters().Length == 0)
                            subProp.SetValue(subCopy, ClonePropertyValue(subProp.GetValue(val, null)), null);
                    }
                    return subCopy;
                }
            }

            return val;
        }
    }
}