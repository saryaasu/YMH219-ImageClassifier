using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace YMH219_ImageClassifier
{
    public partial class Form1 : Form
    {
        private readonly ImageClassifierService _classifier;
        private readonly PictureBox _pbImage = new PictureBox();
        private readonly Label _lblStatus = new Label();
        private readonly Label _lblPrediction = new Label();
        private readonly ListBox _lstScores = new ListBox();
        private readonly TextBox _txtDatasetPath = new TextBox();

        private readonly Button _btnSelectDataset = new Button();
        private readonly Button _btnTrain = new Button();
        private readonly Button _btnSelectImage = new Button();
        private readonly Button _btnBatchFolder = new Button();
        private readonly Button _btnSaveReport = new Button();

        private string? _lastSelectedImage;
        private ClassificationReport? _lastReport;

        public Form1()
        {
            Text = "YMH219 - ML.NET Görüntü Sınıflandırma";
            ClientSize = new Size(920, 560);
            StartPosition = FormStartPosition.CenterScreen;

            _classifier = new ImageClassifierService(AppDomain.CurrentDomain.BaseDirectory);
            BuildUi();

            string defaultDataset = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dataset");
            if (Directory.Exists(defaultDataset))
                _txtDatasetPath.Text = defaultDataset;

            UpdateStatus(_classifier.IsModelLoaded
                ? "Durum: Eğitilmiş model hazır. Görüntü seçip tahmin alabilirsin."
                : "Durum: Önce veri seti klasörünü seçip Modeli Eğit butonuna bas.",
                _classifier.IsModelLoaded ? Color.DarkGreen : Color.DarkBlue);
        }

        private void BuildUi()
        {
            _lblStatus.SetBounds(16, 12, 888, 24);
            _lblStatus.Font = new Font("Segoe UI", 10, FontStyle.Bold);

            _pbImage.SetBounds(16, 44, 540, 400);
            _pbImage.BorderStyle = BorderStyle.FixedSingle;
            _pbImage.BackColor = Color.FromArgb(24, 24, 24);
            _pbImage.SizeMode = PictureBoxSizeMode.Zoom;

            _lblPrediction.SetBounds(16, 454, 540, 60);
            _lblPrediction.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            _lblPrediction.Text = "Tahmin: Henüz görüntü seçilmedi.";

            var lblDs = new Label { Text = "Veri Seti Klasörü:", Location = new Point(574, 44), Size = new Size(330, 20) };
            _txtDatasetPath.SetBounds(574, 66, 220, 28);

            _btnSelectDataset.Text = "Klasör Seç";
            _btnSelectDataset.SetBounds(802, 65, 102, 30);
            _btnSelectDataset.Click += BtnSelectDataset_Click;

            _btnTrain.Text = "Modeli Eğit";
            _btnTrain.SetBounds(574, 104, 330, 34);
            _btnTrain.Click += BtnTrain_Click;

            _btnSelectImage.Text = "Görüntü Seç ve Tahmin Et";
            _btnSelectImage.SetBounds(574, 146, 330, 36);
            _btnSelectImage.Click += BtnSelectImage_Click;

            _btnBatchFolder.Text = "Klasörü Toplu Tahmin Et";
            _btnBatchFolder.SetBounds(574, 190, 330, 34);
            _btnBatchFolder.Click += BtnBatchFolder_Click;

            _btnSaveReport.Text = "Sonucu Dosyaya Kaydet (.txt)";
            _btnSaveReport.SetBounds(574, 232, 330, 34);
            _btnSaveReport.Click += BtnSaveReport_Click;

            var lblScores = new Label { Text = "Sınıf Güven Skorları:", Location = new Point(574, 276), Size = new Size(330, 20) };
            _lstScores.SetBounds(574, 298, 330, 216);

            Controls.AddRange(new Control[]
            {
                _lblStatus, _pbImage, _lblPrediction, lblDs, _txtDatasetPath,
                _btnSelectDataset, _btnTrain, _btnSelectImage, _btnBatchFolder,
                _btnSaveReport, lblScores, _lstScores
            });
        }

        private void BtnSelectDataset_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Kategori alt klasörlerini içeren veri seti klasörünü seçin"
            };

            if (dialog.ShowDialog() == DialogResult.OK)
            {
                _txtDatasetPath.Text = dialog.SelectedPath;
            }
        }

        private void BtnTrain_Click(object? sender, EventArgs e)
        {
            try
            {
                _btnTrain.Enabled = false;
                UpdateStatus("Durum: Model eğitiliyor, lütfen bekleyin...", Color.DarkOrange);
                Application.DoEvents();

                string summary = _classifier.TrainModel(_txtDatasetPath.Text.Trim());
                UpdateStatus($"Durum: {summary}", Color.DarkGreen);
                MessageBox.Show(summary, "Eğitim Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                UpdateStatus("Durum: Eğitim başarısız.", Color.Firebrick);
                MessageBox.Show(ex.Message, "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _btnTrain.Enabled = true;
            }
        }

        private void BtnSelectImage_Click(object? sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Sınıflandırılacak Görüntüyü Seç",
                Filter = "Görüntü Dosyaları (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                var oldImg = _pbImage.Image;
                using (var fs = new FileStream(dialog.FileName, FileMode.Open, FileAccess.Read))
                {
                    _pbImage.Image = Image.FromStream(fs);
                }
                oldImg?.Dispose();

                _lastSelectedImage = dialog.FileName;
                var report = _classifier.PredictImage(dialog.FileName);
                _lastReport = report;

                _lblPrediction.Text = $"Tahmin: {report.PredictedLabel}\nGüven Skoru: %{report.Confidence * 100:F2}";
                _lstScores.Items.Clear();
                foreach (var item in report.AllScores)
                    _lstScores.Items.Add(item.DisplayText);

                UpdateStatus($"Durum: '{Path.GetFileName(dialog.FileName)}' sınıflandırıldı.", Color.DarkGreen);
            }
            catch (Exception ex)
            {
                UpdateStatus("Durum: Tahmin hatası.", Color.Firebrick);
                MessageBox.Show(ex.Message, "Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnBatchFolder_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Toplu tahmin yapılacak görüntü klasörünü seçin"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                var batchResults = _classifier.PredictFolder(dialog.SelectedPath);
                _lstScores.Items.Clear();

                var sb = new StringBuilder();
                foreach (var r in batchResults)
                {
                    string line = $"{r.FileName} -> {r.PredictedLabel} (%{r.Confidence * 100:F1})";
                    _lstScores.Items.Add(line);
                    sb.AppendLine(line);
                }

                UpdateStatus($"Durum: {batchResults.Count} görüntü toplu tahmin edildi.", Color.DarkGreen);
                MessageBox.Show(sb.ToString(), "Toplu Tahmin Sonuçları", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Toplu Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BtnSaveReport_Click(object? sender, EventArgs e)
        {
            if (_lastReport == null || string.IsNullOrWhiteSpace(_lastSelectedImage))
            {
                MessageBox.Show("Kaydedilecek bir tahmin sonucu bulunmuyor.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog
            {
                Title = "Tahmin Sonucunu Kaydet",
                Filter = "Metin Dosyası (*.txt)|*.txt",
                FileName = "tahmin_sonucu.txt"
            };

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine($"Tarih: {DateTime.Now}");
                sb.AppendLine($"Dosya: {_lastSelectedImage}");
                sb.AppendLine($"Tahmin Edilen Kategori: {_lastReport.PredictedLabel}");
                sb.AppendLine($"Güven Skoru: %{_lastReport.Confidence * 100:F2}");
                sb.AppendLine("Tüm Sınıf Skorları:");
                foreach (var s in _lastReport.AllScores)
                    sb.AppendLine($" - {s.DisplayText}");

                File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                UpdateStatus($"Durum: Sonuç '{Path.GetFileName(sfd.FileName)}' dosyasına kaydedildi.", Color.DarkBlue);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateStatus(string text, Color color)
        {
            _lblStatus.Text = text;
            _lblStatus.ForeColor = color;  
        }
    }
}