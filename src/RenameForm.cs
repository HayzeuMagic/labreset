// Lab Reset - "Rename PCs" window: give every PC in the list its own name. C# 5 / .NET Framework 4.5+ compatible.
// The names are only labels inside Lab Reset (list, tiles, log). The PCs' Windows computer names are not changed.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace LabReset
{
    public class RenameForm : Form
    {
        readonly DataGridView grid;

        /// <summary>The new name of every PC (empty = back to its default name, e.g. "PC 62"). Set when the window closes with OK.</summary>
        public readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <param name="pcs">The PCs in the list, in the order to show them.</param>
        /// <param name="focusPc">The PC whose name box gets the cursor (or null for the first).</param>
        public RenameForm(List<string> pcs, string focusPc, Font font)
        {
            Text = "Rename PCs";
            Font = font;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 520);
            MinimumSize = new Size(420, 300);
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;

            var hint = new Label
            {
                Dock = DockStyle.Top, Height = 40, Padding = new Padding(8, 8, 8, 0), ForeColor = SystemColors.GrayText,
                Text = "Type a name for each PC (e.g. \"Front row left\"). Leave it empty to use the PC number.\n" +
                       "The name is only shown in Lab Reset - the PC's Windows computer name doesn't change."
            };

            grid = new DataGridView
            {
                Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false,
                RowHeadersVisible = false, SelectionMode = DataGridViewSelectionMode.CellSelect, MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, BackgroundColor = SystemColors.Window,
                EditMode = DataGridViewEditMode.EditOnEnter, BorderStyle = BorderStyle.None
            };
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "PC", ReadOnly = true, FillWeight = 22 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "IP address / computer", ReadOnly = true, FillWeight = 33 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Name", MaxInputLength = PcNames.MaxNameLength, FillWeight = 45 });
            foreach (DataGridViewColumn c in grid.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns[0].DefaultCellStyle.ForeColor = SystemColors.GrayText;
            grid.Columns[1].DefaultCellStyle.ForeColor = SystemColors.GrayText;

            foreach (string pc in pcs)
            {
                int r = grid.Rows.Add(PcNames.DefaultNumber(pc), pc == PcNames.ThisPc ? Environment.MachineName : pc, PcNames.GetName(pc) ?? "");
                grid.Rows[r].Tag = pc;
            }

            // Enter moves down to the next PC's name (DataGridView default), so the whole lab can be renamed by typing name, Enter, name, Enter...

            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, AutoSize = true, Padding = new Padding(10, 1, 10, 1) };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true, Padding = new Padding(4, 1, 4, 1) };
            var clear = new Button { Text = "Clear all names", AutoSize = true, Padding = new Padding(4, 1, 4, 1) };
            clear.Click += (s, e) =>
            {
                grid.EndEdit();
                foreach (DataGridViewRow r in grid.Rows) r.Cells[2].Value = "";
            };
            var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(6) };
            buttons.Controls.AddRange(new Control[] { cancel, ok, clear });
            AcceptButton = null; // Enter is used to move to the next row
            CancelButton = cancel;

            Controls.Add(grid);
            Controls.Add(hint);
            Controls.Add(buttons);

            FormClosing += (s, e) =>
            {
                if (DialogResult != DialogResult.OK) return;
                grid.EndEdit();
                foreach (DataGridViewRow r in grid.Rows)
                    Names[(string)r.Tag] = PcNames.CleanName(Convert.ToString(r.Cells[2].Value));
            };

            Shown += (s, e) =>
            {
                if (grid.Rows.Count == 0) return;
                DataGridViewRow row = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => string.Equals((string)r.Tag, focusPc, StringComparison.OrdinalIgnoreCase)) ?? grid.Rows[0];
                grid.CurrentCell = row.Cells[2];
                grid.BeginEdit(true);
            };
        }
    }
}
