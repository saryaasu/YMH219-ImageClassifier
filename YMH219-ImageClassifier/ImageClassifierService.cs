using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Vision;

namespace YMH219_ImageClassifier
{
    public class ImageInput
    {
        public byte[] Image { get; set; } = Array.Empty<byte>();
        public string Label { get; set; } = string.Empty;
    }

    public class ImagePrediction
    {
        [ColumnName("PredictedLabel")]
        public string PredictedLabel { get; set; } = string.Empty;

        public float[] Score { get; set; } = Array.Empty<float>();
    }

    public class ClassScoreItem
    {
        public string Label { get; set; } = string.Empty;
        public float Score { get; set; }
        public string DisplayText => $"{Label}: %{Score * 100:F1}";
    }

    public class ClassificationReport
    {
        public string PredictedLabel { get; set; } = string.Empty;
        public float Confidence { get; set; }
        public List<ClassScoreItem> AllScores { get; set; } = new List<ClassScoreItem>();
    }

    public class ImageClassifierService
    {
        private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };
        private readonly MLContext _mlContext;
        private readonly string _modelPath;
        private ITransformer? _trainedModel;
        private List<string> _labels = new List<string>();

        public bool IsModelLoaded => _trainedModel != null;
        public string ModelPath => _modelPath;

        public ImageClassifierService(string baseDirectory)
        {
            _mlContext = new MLContext(seed: 42);
            _modelPath = Path.Combine(baseDirectory, "waste_classifier_model.zip");
            TryLoadExistingModel();
        }

        public bool TryLoadExistingModel()
        {
            if (!File.Exists(_modelPath))
            {
                _trainedModel = null;
                return false;
            }

            try
            {
                _trainedModel = _mlContext.Model.Load(_modelPath, out var schema);
                LoadLabelsFromSchema(schema);
                return _trainedModel != null;
            }
            catch
            {
                _trainedModel = null;
                return false;
            }
        }

        private void LoadLabelsFromSchema(DataViewSchema schema)
        {
            _labels.Clear();
            var labelColumn = schema.GetColumnOrNull("PredictedLabel");
            if (labelColumn.HasValue)
            {
                VBuffer<ReadOnlyMemory<char>> slotNames = default;
                labelColumn.Value.GetSlotNames(ref slotNames);
                foreach (var item in slotNames.DenseValues())
                {
                    _labels.Add(item.ToString());
                }
            }
        }

        public string TrainModel(string datasetFolder)
        {
            if (string.IsNullOrWhiteSpace(datasetFolder) || !Directory.Exists(datasetFolder))
                throw new DirectoryNotFoundException("Veri seti klasörü bulunamadı.");

            var categoryDirs = Directory.GetDirectories(datasetFolder);
            if (categoryDirs.Length < 2)
                throw new InvalidOperationException("En az 2 kategori klasörü olmalıdır.");

            var samples = new List<ImageInput>();
            foreach (var dir in categoryDirs)
            {
                string label = Path.GetFileName(dir);
                var files = Directory.GetFiles(dir)
                    .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()));

                foreach (var file in files)
                {
                    samples.Add(new ImageInput
                    {
                        Image = File.ReadAllBytes(file),
                        Label = label
                    });
                }
            }

            if (samples.Count < 4)
                throw new InvalidOperationException("Eğitim için yeterli sayıda geçerli görüntü bulunamadı.");

            IDataView dataView = _mlContext.Data.LoadFromEnumerable(samples);
            IDataView shuffledData = _mlContext.Data.ShuffleRows(dataView, seed: 42);

            var labelMapping = _mlContext.Transforms.Conversion
                .MapValueToKey(outputColumnName: "LabelAsKey", inputColumnName: nameof(ImageInput.Label));

            var trainerOptions = new ImageClassificationTrainer.Options
            {
                FeatureColumnName = nameof(ImageInput.Image),
                LabelColumnName = "LabelAsKey",
                Arch = ImageClassificationTrainer.Architecture.MobilenetV2,
                Epoch = 10,
                BatchSize = 8,
                LearningRate = 0.01f
            };

            var pipeline = labelMapping
                .Append(_mlContext.MulticlassClassification.Trainers.ImageClassification(trainerOptions))
                .Append(_mlContext.Transforms.Conversion.MapKeyToValue(
                    outputColumnName: "PredictedLabel",
                    inputColumnName: "PredictedLabel"));

            _trainedModel = pipeline.Fit(shuffledData);
            _mlContext.Model.Save(_trainedModel, shuffledData.Schema, _modelPath);
            LoadLabelsFromSchema(_trainedModel.GetOutputSchema(shuffledData.Schema));

            return $"Model eğitildi ({categoryDirs.Length} kategori, {samples.Count} görüntü). Kayıt: {Path.GetFileName(_modelPath)}";
        }

        public ClassificationReport PredictImage(string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) || !File.Exists(imagePath))
                throw new FileNotFoundException("Seçilen görüntü dosyası bulunamadı.", imagePath);

            if (!SupportedExtensions.Contains(Path.GetExtension(imagePath).ToLowerInvariant()))
                throw new InvalidDataException("Desteklenmeyen görüntü formatı. Lütfen JPG, PNG veya BMP seçin.");

            if (_trainedModel == null && !TryLoadExistingModel())
                throw new InvalidOperationException("Eğitilmiş model bulunamadı. Önce veri setiyle modeli eğitin.");

            var engine = _mlContext.Model.CreatePredictionEngine<ImageInput, ImagePrediction>(_trainedModel);
            var input = new ImageInput { Image = File.ReadAllBytes(imagePath) };
            var prediction = engine.Predict(input);

            var allScores = new List<ClassScoreItem>();
            for (int i = 0; i < prediction.Score.Length; i++)
            {
                string labelName = i < _labels.Count ? _labels[i] : $"Sınıf {i + 1}";
                allScores.Add(new ClassScoreItem
                {
                    Label = labelName,
                    Score = prediction.Score[i]
                });
            }

            allScores = allScores.OrderByDescending(s => s.Score).ToList();
            float topConfidence = allScores.Count > 0 ? allScores[0].Score : 0f;

            return new ClassificationReport
            {
                PredictedLabel = prediction.PredictedLabel,
                Confidence = topConfidence,
                AllScores = allScores
            };
        }

        public List<(string FileName, string PredictedLabel, float Confidence)> PredictFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath))
                throw new DirectoryNotFoundException("Klasör bulunamadı.");

            var files = Directory.GetFiles(folderPath)
                .Where(f => SupportedExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();

            if (files.Count == 0)
                throw new InvalidOperationException("Seçilen klasörde desteklenen görüntü bulunamadı.");

            var results = new List<(string, string, float)>();
            foreach (var file in files)
            {
                var report = PredictImage(file);
                results.Add((Path.GetFileName(file), report.PredictedLabel, report.Confidence));
            }

            return results;
        }
    }
}