using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Notepad
{
    public partial class Form1 : Form
    {
        private string currentFile = "";
        private bool isSaved = true;

        private readonly Stack<string> undoStack = new Stack<string>();
        private readonly Stack<string> redoStack = new Stack<string>();

        private string lastText = "";
        private bool suppressHistory = false;
        private string searchText = "";

        private readonly PrintDocument printDocument = new PrintDocument();
        private string printText = "";
        private int printPosition = 0;

        // Created or found at runtime so this code does not require a
        // Designer control named statusStrip1.
        private StatusStrip _statusStrip;
        private ToolStripStatusLabel _statusLabel;

        public Form1()
        {
            InitializeComponent();

            // Remove first to prevent duplicate event subscriptions if the
            // Designer has already connected these events.
            richTextBox.TextChanged -= richTextBox_TextChanged;
            richTextBox.TextChanged += richTextBox_TextChanged;

            richTextBox.SelectionChanged -= richTextBox_SelectionChanged;
            richTextBox.SelectionChanged += richTextBox_SelectionChanged;

            printDocument.PrintPage -= PrintDocument_PrintPage;
            printDocument.PrintPage += PrintDocument_PrintPage;

            FormClosing -= Form1_FormClosing;
            FormClosing += Form1_FormClosing;

            CreateOrFindStatusBar();

            lastText = richTextBox.Text;
            Text = "Untitled - Notepad";
            UpdateStatusBar();
            windowWrapToolStripMenuItem.Checked = richTextBox.WordWrap;
        }

        private void CreateOrFindStatusBar()
        {
            _statusStrip = Controls.Find("statusStrip1", true)
                .FirstOrDefault() as StatusStrip;

            if (_statusStrip == null)
            {
                _statusStrip = new StatusStrip();
                _statusStrip.Name = "notepadStatusStrip";
                Controls.Add(_statusStrip);
            }

            _statusLabel = _statusStrip.Items
                .OfType<ToolStripStatusLabel>()
                .FirstOrDefault();

            if (_statusLabel == null)
            {
                _statusLabel = new ToolStripStatusLabel();
                _statusStrip.Items.Add(_statusLabel);
            }

            _statusStrip.Dock = DockStyle.Bottom;
            _statusStrip.Visible = true;
        }

        // ------------------------------------------------------------
        // TEXT CHANGE AND STATUS BAR
        // ------------------------------------------------------------

        private void richTextBox_TextChanged(object sender, EventArgs e)
        {
            if (!suppressHistory)
            {
                undoStack.Push(lastText);
                redoStack.Clear();

                lastText = richTextBox.Text;
                isSaved = false;
            }

            UpdateStatusBar();
        }

        private void richTextBox_SelectionChanged(object sender, EventArgs e)
        {
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            if (_statusLabel == null || richTextBox == null)
                return;

            int characterPosition = richTextBox.SelectionStart;
            int line = richTextBox.GetLineFromCharIndex(characterPosition) + 1;
            int lineStart = richTextBox.GetFirstCharIndexOfCurrentLine();
            int column = characterPosition - Math.Max(0, lineStart) + 1;

            _statusLabel.Text = "Ln " + line + ", Col " + column +
                                "    |    " + richTextBox.TextLength + " characters";
        }

        private void SetEditorText(string text, bool saved)
        {
            suppressHistory = true;
            richTextBox.Text = text;
            lastText = text;
            suppressHistory = false;

            isSaved = saved;
            UpdateStatusBar();
        }

        // ------------------------------------------------------------
        // FILE MENU
        // ------------------------------------------------------------

        private void newToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!ConfirmSave())
                return;

            SetEditorText("", true);
            currentFile = "";
            undoStack.Clear();
            redoStack.Clear();
            Text = "Untitled - Notepad";
        }

        private void openCtrlOToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!ConfirmSave())
                return;

            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "Open File";
                dialog.Filter = "Text Documents (*.txt)|*.txt|Rich Text Documents (*.rtf)|*.rtf|All Files (*.*)|*.*";

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        if (Path.GetExtension(dialog.FileName).Equals(".rtf",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            richTextBox.LoadFile(dialog.FileName, RichTextBoxStreamType.RichText);
                            SetEditorTextAfterRichTextLoad();
                        }
                        else
                        {
                            SetEditorText(File.ReadAllText(dialog.FileName), true);
                        }

                        currentFile = dialog.FileName;
                        undoStack.Clear();
                        redoStack.Clear();
                        lastText = richTextBox.Text;
                        isSaved = true;
                        Text = Path.GetFileName(currentFile) + " - Notepad";
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Unable to open file:\n" + ex.Message,
                            "Open", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void SetEditorTextAfterRichTextLoad()
        {
            suppressHistory = true;
            lastText = richTextBox.Text;
            suppressHistory = false;
            isSaved = true;
            UpdateStatusBar();
        }

        private void saveCtrlSToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFile();
        }

        private bool SaveFile()
        {
            if (string.IsNullOrEmpty(currentFile))
                return SaveAsFile();

            try
            {
                if (Path.GetExtension(currentFile).Equals(".rtf",
                    StringComparison.OrdinalIgnoreCase))
                {
                    richTextBox.SaveFile(currentFile, RichTextBoxStreamType.RichText);
                }
                else
                {
                    File.WriteAllText(currentFile, richTextBox.Text);
                }

                isSaved = true;
                Text = Path.GetFileName(currentFile) + " - Notepad";
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to save file:\n" + ex.Message,
                    "Save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void saveAsCtrlShiftSToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveAsFile();
        }

        private bool SaveAsFile()
        {
            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = "Save As";
                dialog.Filter = "Text Documents (*.txt)|*.txt|Rich Text Documents (*.rtf)|*.rtf|All Files (*.*)|*.*";
                dialog.DefaultExt = "txt";
                dialog.AddExtension = true;

                if (dialog.ShowDialog() != DialogResult.OK)
                    return false;

                try
                {
                    if (Path.GetExtension(dialog.FileName).Equals(".rtf",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        richTextBox.SaveFile(dialog.FileName, RichTextBoxStreamType.RichText);
                    }
                    else
                    {
                        File.WriteAllText(dialog.FileName, richTextBox.Text);
                    }

                    currentFile = dialog.FileName;
                    isSaved = true;
                    Text = Path.GetFileName(currentFile) + " - Notepad";
                    return true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unable to save file:\n" + ex.Message,
                        "Save As", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        private void existToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void newWindowToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Form1 newForm = new Form1();
            newForm.Show();
        }

        // ------------------------------------------------------------
        // PAGE SETUP AND PRINT
        // ------------------------------------------------------------

        private void pageSetupToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (PageSetupDialog dialog = new PageSetupDialog())
            {
                dialog.Document = printDocument;
                dialog.ShowDialog(this);
            }
        }

        private void printCtrlPToolStripMenuItem_Click(object sender, EventArgs e)
        {
            printText = richTextBox.Text;
            printPosition = 0;

            using (PrintDialog dialog = new PrintDialog())
            {
                dialog.Document = printDocument;
                dialog.UseEXDialog = true;

                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    try
                    {
                        printDocument.Print();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Printing failed:\n" + ex.Message,
                            "Print", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void PrintDocument_PrintPage(object sender, PrintPageEventArgs e)
        {
            if (string.IsNullOrEmpty(printText))
            {
                e.HasMorePages = false;
                return;
            }

            string remainingText = printText.Substring(printPosition);
            RectangleF bounds = e.MarginBounds;

            using (StringFormat format = new StringFormat())
            {
                int charactersFitted;
                int linesFilled;

                e.Graphics.MeasureString(
                    remainingText,
                    richTextBox.Font,
                    bounds.Size,
                    format,
                    out charactersFitted,
                    out linesFilled);

                if (charactersFitted <= 0)
                {
                    e.HasMorePages = false;
                    return;
                }

                string pageText = remainingText.Substring(0, charactersFitted);

                e.Graphics.DrawString(
                    pageText,
                    richTextBox.Font,
                    Brushes.Black,
                    bounds,
                    format);

                printPosition += charactersFitted;
                e.HasMorePages = printPosition < printText.Length;
            }
        }

        // ------------------------------------------------------------
        // EDIT MENU
        // ------------------------------------------------------------

        private void dateTimeCtrlTToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.SelectedText = DateTime.Now.ToString();
        }

        private void undoToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (undoStack.Count == 0)
                return;

            redoStack.Push(richTextBox.Text);
            string previousText = undoStack.Pop();
            SetEditorText(previousText, false);
        }

        private void redoCtrlYToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (redoStack.Count == 0)
                return;

            undoStack.Push(richTextBox.Text);
            string nextText = redoStack.Pop();
            SetEditorText(nextText, false);
        }

        private void copyCtrlCToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.Copy();
        }

        private void pastCtrlVToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.Paste();
        }

        private void cutCtrlXToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.Cut();
        }

        private void deleteDelToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.SelectedText = "";
        }

        private void selectAllCtrlAToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.SelectAll();
        }

        // ------------------------------------------------------------
        // FIND, FIND NEXT, FIND PREVIOUS, REPLACE AND GO TO
        // ------------------------------------------------------------

        private void findToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string input = GetInput("Enter text to find:", "Find");

            if (string.IsNullOrEmpty(input))
                return;

            searchText = input;
            FindNext();
        }

        private void FindNext()
        {
            if (string.IsNullOrEmpty(searchText))
                return;

            int start = richTextBox.SelectionStart + richTextBox.SelectionLength;
            int index = -1;

            if (start <= richTextBox.TextLength)
            {
                index = richTextBox.Text.IndexOf(
                    searchText, start, StringComparison.OrdinalIgnoreCase);
            }

            if (index == -1 && start > 0)
            {
                index = richTextBox.Text.IndexOf(
                    searchText, 0, StringComparison.OrdinalIgnoreCase);
            }

            if (index >= 0)
            {
                richTextBox.Select(index, searchText.Length);
                richTextBox.Focus();
            }
            else
            {
                MessageBox.Show("Text not found.", "Find",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void findNextToolStripMenuItem_Click(object sender, EventArgs e)
        {
            FindNext();
        }

        private void findPrivuesToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(searchText))
            {
                findToolStripMenuItem_Click(sender, e);
                return;
            }

            int start = richTextBox.SelectionStart - 1;
            int lastPossibleStart = Math.Min(
                start, richTextBox.TextLength - searchText.Length);

            int index = -1;

            for (int i = lastPossibleStart; i >= 0; i--)
            {
                if (string.Compare(
                    richTextBox.Text, i,
                    searchText, 0,
                    searchText.Length,
                    StringComparison.OrdinalIgnoreCase) == 0)
                {
                    index = i;
                    break;
                }
            }

            if (index >= 0)
            {
                richTextBox.Select(index, searchText.Length);
                richTextBox.Focus();
            }
            else
            {
                MessageBox.Show("Text not found.", "Find Previous",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void repalceCtrlHToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string oldText = GetInput("Enter text to replace:", "Replace");

            if (string.IsNullOrEmpty(oldText))
                return;

            string newText = GetInput("Enter replacement text:", "Replace");

            if (newText == null)
                return;

            string content = richTextBox.Text;
            string updatedText = content.Replace(oldText, newText);

            if (content == updatedText)
            {
                MessageBox.Show("Text not found.", "Replace",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            richTextBox.Text = updatedText;
        }

        private void goToCtrlGToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string input = GetInput("Enter line number:", "Go To");
            int lineNumber;

            if (!int.TryParse(input, out lineNumber))
                return;

            if (lineNumber < 1 || lineNumber > richTextBox.Lines.Length)
            {
                MessageBox.Show("Invalid line number.", "Go To",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int index = richTextBox.GetFirstCharIndexFromLine(lineNumber - 1);

            if (index >= 0)
            {
                richTextBox.Select(index, 0);
                richTextBox.Focus();
            }
        }

        // ------------------------------------------------------------
        // SEARCH WITH BING
        // ------------------------------------------------------------

        private void searchWithBignToolStripMenuItem_Click(object sender, EventArgs e)
        {
            string selectedText = richTextBox.SelectedText;

            if (string.IsNullOrWhiteSpace(selectedText))
            {
                MessageBox.Show("Please select text before searching.",
                    "Search", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string url = "https://www.bing.com/search?q=" +
                         Uri.EscapeDataString(selectedText);

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to open the browser:\n" + ex.Message,
                    "Search", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ------------------------------------------------------------
        // VIEW MENU
        // ------------------------------------------------------------

        private void windowWrapToolStripMenuItem_Click(object sender, EventArgs e)
        {
            richTextBox.WordWrap = false;
            richTextBox.ScrollBars = RichTextBoxScrollBars.Both;

            windowWrapToolStripMenuItem.Checked = false;
        }
        private void fontToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (FontDialog dialog = new FontDialog())
            {
                dialog.Font = richTextBox.SelectionFont ?? richTextBox.Font;
                dialog.ShowEffects = true;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (richTextBox.SelectionLength > 0)
                        richTextBox.SelectionFont = dialog.Font;
                    else
                        richTextBox.Font = dialog.Font;
                }
            }
        }

        private void colorToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (ColorDialog dialog = new ColorDialog())
            {
                dialog.Color = richTextBox.SelectionColor;

                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    if (richTextBox.SelectionLength > 0)
                        richTextBox.SelectionColor = dialog.Color;
                    else
                        richTextBox.ForeColor = dialog.Color;
                }
            }
        }

        private void zoomToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using (Form zoomForm = new Form())
            using (Label label = new Label())
            using (NumericUpDown zoomValue = new NumericUpDown())
            using (Button okButton = new Button())
            using (Button cancelButton = new Button())
            {
                zoomForm.Text = "Zoom";
                zoomForm.ClientSize = new Size(300, 145);
                zoomForm.StartPosition = FormStartPosition.CenterParent;
                zoomForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                zoomForm.MaximizeBox = false;
                zoomForm.MinimizeBox = false;

                label.Text = "Zoom percentage (50 - 300):";
                label.AutoSize = true;
                label.Location = new Point(15, 15);

                zoomValue.Location = new Point(15, 45);
                zoomValue.Minimum = 50;
                zoomValue.Maximum = 300;
                zoomValue.Value = Math.Max(50, Math.Min(300,
                    (decimal)Math.Round(richTextBox.ZoomFactor * 100)));

                okButton.Text = "OK";
                okButton.Location = new Point(15, 85);
                okButton.DialogResult = DialogResult.OK;

                cancelButton.Text = "Cancel";
                cancelButton.Location = new Point(100, 85);
                cancelButton.DialogResult = DialogResult.Cancel;

                zoomForm.Controls.Add(label);
                zoomForm.Controls.Add(zoomValue);
                zoomForm.Controls.Add(okButton);
                zoomForm.Controls.Add(cancelButton);
                zoomForm.AcceptButton = okButton;
                zoomForm.CancelButton = cancelButton;

                if (zoomForm.ShowDialog(this) == DialogResult.OK)
                    richTextBox.ZoomFactor = (float)zoomValue.Value / 100f;
            }
        }

        private void statusBarToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (_statusStrip == null)
                CreateOrFindStatusBar();

            _statusStrip.Visible = !_statusStrip.Visible;
            statusBarToolStripMenuItem.Checked = _statusStrip.Visible;
        }

        // ------------------------------------------------------------
        // HELP AND ABOUT MENU
        // ------------------------------------------------------------

        private void viewHelpToolStripMenuItem_Click(object sender, EventArgs e)
        {
            OpenWebPage("https://support.microsoft.com/windows", "Help");
        }

        private void sendFeedbackToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Replace this sample address with your own feedback email.
            OpenWebPage("mailto:feedback@example.com?subject=Notepad%20Feedback",
                "Send Feedback");
        }

        private void aboutNotebookToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "My Notepad Clone\n\n" +
                "Version: 1.0\n\n" +
                "A text editor developed using C# and .NET Windows Forms.\n\n" +
                "Features: create, open, save, edit, format, find, and print text.",
                "About Notepad",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void aboutDeveloperToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "About Developer\n\n" +
                "Developer: Aklilu Abera\n" +
                "Technology: C# and .NET Windows Forms\n" +
                "Project: Notepad Clone",
                "About Developer",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }

        private void OpenWebPage(string address, string featureName)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = address,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unable to open " + featureName + ":\n" + ex.Message,
                    featureName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ------------------------------------------------------------
        // SIMPLE INPUT DIALOG - C# ONLY
        // ------------------------------------------------------------

        private string GetInput(string message, string title)
        {
            using (Form prompt = new Form())
            using (Label label = new Label())
            using (TextBox input = new TextBox())
            using (Button ok = new Button())
            using (Button cancel = new Button())
            {
                prompt.Width = 400;
                prompt.Height = 170;
                prompt.Text = title;
                prompt.StartPosition = FormStartPosition.CenterParent;
                prompt.FormBorderStyle = FormBorderStyle.FixedDialog;
                prompt.MaximizeBox = false;
                prompt.MinimizeBox = false;

                label.Text = message;
                label.Left = 20;
                label.Top = 15;
                label.Width = 340;

                input.Left = 20;
                input.Top = 45;
                input.Width = 340;

                ok.Text = "OK";
                ok.Left = 190;
                ok.Top = 85;
                ok.Width = 75;
                ok.DialogResult = DialogResult.OK;

                cancel.Text = "Cancel";
                cancel.Left = 280;
                cancel.Top = 85;
                cancel.Width = 75;
                cancel.DialogResult = DialogResult.Cancel;

                prompt.Controls.Add(label);
                prompt.Controls.Add(input);
                prompt.Controls.Add(ok);
                prompt.Controls.Add(cancel);

                prompt.AcceptButton = ok;
                prompt.CancelButton = cancel;

                return prompt.ShowDialog(this) == DialogResult.OK
                    ? input.Text
                    : null;
            }
        }

        // ------------------------------------------------------------
        // SAVE CONFIRMATION AND FORM CLOSING
        // ------------------------------------------------------------

        private bool ConfirmSave()
        {
            if (isSaved)
                return true;

            DialogResult result = MessageBox.Show(
                "Do you want to save changes?",
                "Notepad",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);

            if (result == DialogResult.Cancel)
                return false;

            if (result == DialogResult.Yes)
                return SaveFile();

            return true;
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!ConfirmSave())
                e.Cancel = true;
        }
    }
}
