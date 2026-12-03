using MathApp.Helpers;
using MathApp.Models;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace MathApp.UI
{
    public class PropertyPanel : UserControl
    {
        private MathTool _selectedTool;
        private bool _switchingBlock;
        private FlowLayoutPanel _mainPanel;

        // ВСЕ ПОЛЯ - ТЕПЕРЬ TextBox (вместо NumericUpDown)
        private TextBox _txtValueA;
        private TextBox _txtValueB;
        private TextBox _txtChartPoints;
        private TextBox _txtFrequency;
        private TextBox _txtAmplitude;
        private TextBox _txtDelay;
        private TextBox _txtSignalDuration;
        private TextBox _txtPhase;
        private TextBox _txtStepDuration;
        private TextBox _txtRiseTime;
        private TextBox _txtFallTime;
        private TextBox _txtGain;
        private TextBox _txtEffectiveArea;
        private TextBox _txtDistance;
        private TextBox _txtAttenuation;
        private TextBox _txtRadarCrossSection;
        private TextBox _txtTimeConstant;
        private TextBox _txtBitResolution;
        private TextBox _txtSamplingRate;
        private TextBox _txtReferenceVoltage;
        private TextBox _txtAdc2Rho;
        private TextBox _txtAdc2C;
        private TextBox _txtAdc2R;
        private TextBox _txtAdc2L;
        private TextBox _txtStepSize;

        private ComboBox _cmbFileMode;
        private Button _btnSelectInputFile;
        private Button _btnSelectOutputFile;
        private Button _btnExportResult;
        private Label _lblInputFile;
        private Label _lblOutputFile;
        private Label _lblPointsCount;

        public event EventHandler ParametersChanged;

        public PropertyPanel()
        {
            InitializeComponent();
            this.Visible = false;
        }

        private void InitializeComponent()
        {
            this.Size = new Size(340, 700);
            this.BackColor = Color.FromArgb(248, 249, 250);
            this.AutoScroll = true;

            _mainPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(5, 5, 5, 5),
                BackColor = Color.FromArgb(248, 249, 250)
            };
            this.Controls.Add(_mainPanel);

            // Создаём все TextBox с поддержкой инженерного ввода
            _txtValueA = CreateEngineeringTextBox("0");
            _txtValueB = CreateEngineeringTextBox("0");
            _txtChartPoints = CreateNumericTextBox("200", 10, 5000);
            _txtFrequency = CreateEngineeringTextBox("1", "Hz");
            _txtAmplitude = CreateEngineeringTextBox("1", "V");
            _txtDelay = CreateEngineeringTextBox("0", "s");
            _txtSignalDuration = CreateEngineeringTextBox("0.001", "s");
            _txtPhase = CreateNumericTextBox("0", 0, 360);
            _txtStepDuration = CreateEngineeringTextBox("0.001", "s");
            _txtRiseTime = CreateEngineeringTextBox("0.1", "s");
            _txtFallTime = CreateEngineeringTextBox("0.1", "s");
            _txtGain = CreateEngineeringTextBox("10");
            _txtEffectiveArea = CreateEngineeringTextBox("0.1", "m²");
            _txtDistance = CreateEngineeringTextBox("1000", "m");
            _txtAttenuation = CreateEngineeringTextBox("0.01", "dB/m");
            _txtRadarCrossSection = CreateEngineeringTextBox("1", "m²");
            _txtTimeConstant = CreateEngineeringTextBox("1", "s");
            _txtBitResolution = CreateNumericTextBox("12", 1, 24);
            _txtSamplingRate = CreateEngineeringTextBox("10000", "Hz");
            _txtReferenceVoltage = CreateEngineeringTextBox("5", "V");
            _txtAdc2Rho = CreateEngineeringTextBox("50", "Ω");
            _txtAdc2C = CreateEngineeringTextBox("70 pF", "F");
            _txtAdc2R = CreateEngineeringTextBox("50", "Ω");
            _txtAdc2L = CreateEngineeringTextBox("90 nH", "H");
            _txtStepSize = CreateEngineeringTextBox("0.01", "s");

            _cmbFileMode = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Color.White, ForeColor = Color.Black };
            _cmbFileMode.Items.AddRange(new object[] { "Режим чтения", "Режим записи" });
            _cmbFileMode.SelectedIndex = 0;
            _btnSelectInputFile = new Button { Text = "Выбрать файл", BackColor = Color.FromArgb(240, 240, 240), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
            _btnSelectOutputFile = new Button { Text = "Выбрать файл", BackColor = Color.FromArgb(240, 240, 240), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
            _btnExportResult = new Button { Text = "Сохранить", BackColor = Color.FromArgb(240, 240, 240), ForeColor = Color.Black, FlatStyle = FlatStyle.Flat };
            _lblInputFile = new Label { Text = "Файл: не выбран", ForeColor = Color.Black, Font = new Font("Segoe UI", 8) };
            _lblOutputFile = new Label { Text = "Файл: не выбран", ForeColor = Color.Black, Font = new Font("Segoe UI", 8) };
            _lblPointsCount = new Label { Text = "Данных: 0", ForeColor = Color.Black, Font = new Font("Segoe UI", 8) };

            _cmbFileMode.SelectedIndexChanged += (s, e) => { if (!_switchingBlock) UpdateFileModeVisibility(); };
            _btnSelectInputFile.Click += (s, e) => SelectInputFile();
            _btnSelectOutputFile.Click += (s, e) => SelectOutputFile();
            _btnExportResult.Click += (s, e) => ExportResult();

            // Подписка на события
            _txtValueA.Leave += (s, e) => { if (!_switchingBlock) ApplyValueA(); };
            _txtValueB.Leave += (s, e) => { if (!_switchingBlock) ApplyValueB(); };
            _txtChartPoints.Leave += (s, e) => { if (!_switchingBlock) ApplyChartPoints(); };
            _txtFrequency.Leave += (s, e) => { if (!_switchingBlock) ApplyFrequency(); };
            _txtStepDuration.Leave += (s, e) => { if (!_switchingBlock) ApplyStepDuration(); };
            _txtAmplitude.Leave += (s, e) => { if (!_switchingBlock) ApplyAmplitude(); };
            _txtDelay.Leave += (s, e) => { if (!_switchingBlock) ApplyDelay(); };
            _txtSignalDuration.Leave += (s, e) => { if (!_switchingBlock) ApplySignalDuration(); };
            _txtPhase.Leave += (s, e) => { if (!_switchingBlock) ApplyPhase(); };
            _txtRiseTime.Leave += (s, e) => { if (!_switchingBlock) ApplyRiseTime(); };
            _txtFallTime.Leave += (s, e) => { if (!_switchingBlock) ApplyFallTime(); };
            _txtGain.Leave += (s, e) => { if (!_switchingBlock) ApplyGain(); };
            _txtEffectiveArea.Leave += (s, e) => { if (!_switchingBlock) ApplyEffectiveArea(); };
            _txtDistance.Leave += (s, e) => { if (!_switchingBlock) ApplyDistance(); };
            _txtAttenuation.Leave += (s, e) => { if (!_switchingBlock) ApplyAttenuation(); };
            _txtRadarCrossSection.Leave += (s, e) => { if (!_switchingBlock) ApplyRadarCrossSection(); };
            _txtTimeConstant.Leave += (s, e) => { if (!_switchingBlock) ApplyTimeConstant(); };
            _txtBitResolution.Leave += (s, e) => { if (!_switchingBlock) ApplyBitResolution(); };
            _txtSamplingRate.Leave += (s, e) => { if (!_switchingBlock) ApplySamplingRate(); };
            _txtReferenceVoltage.Leave += (s, e) => { if (!_switchingBlock) ApplyReferenceVoltage(); };
            _txtAdc2Rho.Leave += (s, e) => { if (!_switchingBlock) ApplyAdc2Rho(); };
            _txtAdc2C.Leave += (s, e) => { if (!_switchingBlock) ApplyAdc2C(); };
            _txtAdc2R.Leave += (s, e) => { if (!_switchingBlock) ApplyAdc2R(); };
            _txtAdc2L.Leave += (s, e) => { if (!_switchingBlock) ApplyAdc2L(); };
            _txtStepSize.Leave += (s, e) => { if (!_switchingBlock) ApplyStepSize(); };
        }

        // ============ СОЗДАНИЕ КОНТРОЛОВ ============

        private TextBox CreateEngineeringTextBox(string defaultValue, string unit = "")
        {
            var tb = new TextBox
            {
                Text = defaultValue,
                BackColor = Color.White,
                ForeColor = Color.Black,
                BorderStyle = BorderStyle.FixedSingle,
                Width = 100,
                Tag = unit
            };
            return tb;
        }

        private TextBox CreateNumericTextBox(string defaultValue, double min, double max)
        {
            var tb = new TextBox
            {
                Text = defaultValue,
                BackColor = Color.White,
                ForeColor = Color.Black,
                BorderStyle = BorderStyle.FixedSingle,
                Width = 100,
                Tag = new { min, max }
            };
            return tb;
        }

        // ============ ИНЖЕНЕРНЫЙ ПАРСИНГ ============

        private double ParseEngineering(string text, double defaultValue = 0, string expectedUnit = null)
        {
            if (EngineeringParser.TryParse(text, out double result, expectedUnit))
                return result;
            MessageBox.Show("Некорректное число или единица измерения." +
                (string.IsNullOrEmpty(expectedUnit) ? "" : " Ожидается: " + expectedUnit) +
                " Прежнее значение сохранено.", "Некорректный параметр",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return defaultValue;
        }

        private string FormatEngineering(double value, string unit = "")
        {
            return EngineeringParser.ToEngineeringString(value, unit);
        }

        private int ParseInt(string text, int defaultValue = 0, int min = 1, int max = 10000)
        {
            if (int.TryParse(text, out int result))
                return Math.Max(min, Math.Min(max, result));
            return defaultValue;
        }

        // ============ ПРИМЕНЕНИЕ ЗНАЧЕНИЙ ============

        private void ApplyValueA()
        {
            if (_selectedTool != null)
            {
                double v = ParseEngineering(_txtValueA.Text, _selectedTool.CustomValueA);
                _selectedTool.CustomValueA = v;
                _txtValueA.Text = FormatEngineering(v);
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyValueB()
        {
            if (_selectedTool != null)
            {
                double v = ParseEngineering(_txtValueB.Text, _selectedTool.CustomValueB);
                _selectedTool.CustomValueB = v;
                _txtValueB.Text = FormatEngineering(v);
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyChartPoints()
        {
            if (_selectedTool != null)
            {
                _selectedTool.MaxHistorySize = ParseInt(_txtChartPoints.Text, 200, 10, 5000);
                _txtChartPoints.Text = _selectedTool.MaxHistorySize.ToString();
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyFrequency()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Frequency = ParseEngineering(_txtFrequency.Text, _selectedTool.Frequency, "Hz");
                _txtFrequency.Text = FormatEngineering(_selectedTool.Frequency, "Hz");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyDelay()
        {
            if (_selectedTool == null)
                return;

            double value =
                Math.Max(
                    0.0,
                    ParseEngineering(
                        _txtDelay.Text,
                        _selectedTool.Delay, "s"));

            _selectedTool.Delay =
                value;

            _txtDelay.Text =
                FormatEngineering(
                    value,
                    "s");

            ParametersChanged?.Invoke(
                this,
                EventArgs.Empty);
        }
        private void ApplySignalDuration()
        {
            if (_selectedTool == null)
                return;

            double oldValue =
                _selectedTool.SignalDuration;

            double value =
                ParseEngineering(
                    _txtSignalDuration.Text,
                    oldValue, "s");

            if (value <= 0.0 ||
                double.IsNaN(value) ||
                double.IsInfinity(value))
            {
                ShowFrontValidationError(
                    "Длительность сигнала должна быть больше нуля.");

                _txtSignalDuration.Text =
                    FormatEngineering(
                        oldValue,
                        "s");

                return;
            }

            // Связанные параметры проверяются перед запуском моделирования.

            _selectedTool.SignalDuration = value;

            _txtSignalDuration.Text =
                FormatEngineering(
                    value,
                    "s");

            ParametersChanged?.Invoke(
                this,
                EventArgs.Empty);
        }

        private void ApplyAmplitude()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Amplitude = ParseEngineering(_txtAmplitude.Text, _selectedTool.Amplitude, "V");
                _txtAmplitude.Text = FormatEngineering(_selectedTool.Amplitude, "V");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyPhase()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Phase = ParseEngineering(_txtPhase.Text, _selectedTool.Phase, "°");
                _txtPhase.Text = FormatEngineering(_selectedTool.Phase, "°");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        private void ApplyStepDuration()
        {
            if (_selectedTool != null)
            {
                double value = ParseEngineering(
                    _txtStepDuration.Text,
                    _selectedTool.StepDuration, "s");

                value = Math.Max(0.0, value);

                _selectedTool.StepDuration = value;

                _txtStepDuration.Text =
                    FormatEngineering(
                        _selectedTool.StepDuration,
                        "s");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private double ParseTimeSeconds(string text, double defaultValue)
        {
            return ParseEngineering(text, defaultValue, "s");
        }
        private bool ValidateGeneratorFronts(
            MathTool tool,
            double signalDuration,
            double riseTime,
            double fallTime,
            out string error)
        {
            error = null;

            if (tool == null ||
                tool.Type != ToolType.Generator)
            {
                return true;
            }

            const double eps = 1e-15;

            if (signalDuration <= 0.0 ||
                double.IsNaN(signalDuration) ||
                double.IsInfinity(signalDuration))
            {
                error = "Длительность сигнала должна быть больше нуля.";
                return false;
            }

            if (riseTime < 0.0 ||
                fallTime < 0.0 ||
                double.IsNaN(riseTime) ||
                double.IsNaN(fallTime) ||
                double.IsInfinity(riseTime) ||
                double.IsInfinity(fallTime))
            {
                error = "Длительности фронтов должны быть неотрицательными конечными числами.";
                return false;
            }

            if (tool.Waveform == GeneratorWaveform.Trapezoid ||
                tool.Waveform == GeneratorWaveform.Sawtooth)
            {
                if (riseTime + fallTime > signalDuration + eps)
                {
                    error =
                        "Сумма фронта нарастания и фронта спада не может " +
                        "превышать длительность сигнала.";
                    return false;
                }
            }
            else if (tool.Waveform == GeneratorWaveform.Square)
            {
                double half = signalDuration * 0.5;

                if (riseTime > half + eps)
                {
                    error =
                        "Для меандра фронт нарастания не может быть больше " +
                        "половины длительности сигнала.";
                    return false;
                }

                if (fallTime > half + eps)
                {
                    error =
                        "Для меандра фронт спада не может быть больше " +
                        "половины длительности сигнала.";
                    return false;
                }
            }

            return true;
        }

        private void ShowFrontValidationError(string message)
        {
            MessageBox.Show(
                message,
                "Некорректные параметры сигнала",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void ApplyRiseTime()
        {
            if (_selectedTool == null)
                return;

            double oldValue = _selectedTool.RiseTime;

            double value = ParseTimeSeconds(
                _txtRiseTime.Text,
                oldValue);

            if (value < 0.0 || double.IsNaN(value) || double.IsInfinity(value))
            {
                ShowFrontValidationError("Длительность фронта должна быть неотрицательным конечным числом.");
                _txtRiseTime.Text = FormatEngineering(oldValue, "s");
                return;
            }

            // Сумма фронтов проверяется при запуске, а не при редактировании.
            _selectedTool.RiseTime = value;

            _txtRiseTime.Text =
                FormatEngineering(value, "s");

            ParametersChanged?.Invoke(
                this,
                EventArgs.Empty);
        }

        private void ApplyFallTime()
        {
            if (_selectedTool == null)
                return;

            double oldValue = _selectedTool.FallTime;

            double value = ParseTimeSeconds(
                _txtFallTime.Text,
                oldValue);

            if (value < 0.0 || double.IsNaN(value) || double.IsInfinity(value))
            {
                ShowFrontValidationError("Длительность фронта должна быть неотрицательным конечным числом.");
                _txtFallTime.Text = FormatEngineering(oldValue, "s");
                return;
            }

            // Сумма фронтов проверяется при запуске, а не при редактировании.
            _selectedTool.FallTime = value;

            _txtFallTime.Text =
                FormatEngineering(value, "s");

            ParametersChanged?.Invoke(
                this,
                EventArgs.Empty);
        }

        private void ApplyGain()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Gain = ParseEngineering(_txtGain.Text, _selectedTool.Gain);
                _txtGain.Text = FormatEngineering(_selectedTool.Gain);
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyEffectiveArea()
        {
            if (_selectedTool != null)
            {
                _selectedTool.EffectiveArea = ParseEngineering(_txtEffectiveArea.Text, _selectedTool.EffectiveArea, "m²");
                _txtEffectiveArea.Text = FormatEngineering(_selectedTool.EffectiveArea, "m²");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyDistance()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Distance = ParseEngineering(_txtDistance.Text, _selectedTool.Distance, "m");
                _txtDistance.Text = FormatEngineering(_selectedTool.Distance, "m");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyAttenuation()
        {
            if (_selectedTool != null)
            {
                _selectedTool.Attenuation = ParseEngineering(_txtAttenuation.Text, _selectedTool.Attenuation, "dB/m");
                _txtAttenuation.Text = FormatEngineering(_selectedTool.Attenuation, "dB/m");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyRadarCrossSection()
        {
            if (_selectedTool != null)
            {
                _selectedTool.RadarCrossSection = ParseEngineering(_txtRadarCrossSection.Text, _selectedTool.RadarCrossSection, "m²");
                _txtRadarCrossSection.Text = FormatEngineering(_selectedTool.RadarCrossSection, "m²");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyTimeConstant()
        {
            if (_selectedTool != null)
            {
                _selectedTool.TimeConstant = ParseEngineering(_txtTimeConstant.Text, _selectedTool.TimeConstant, "s");
                _txtTimeConstant.Text = FormatEngineering(_selectedTool.TimeConstant, "s");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyStepSize()
        {
            if (_selectedTool != null)
            {
                _selectedTool.StepSize = ParseEngineering(_txtStepSize.Text, _selectedTool.StepSize, "s");
                _txtStepSize.Text = FormatEngineering(_selectedTool.StepSize, "s");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyBitResolution()
        {
            if (_selectedTool != null)
            {
                _selectedTool.BitResolution = ParseInt(_txtBitResolution.Text, 12, 1, 24);
                _txtBitResolution.Text = _selectedTool.BitResolution.ToString();
                _selectedTool.QuantizationStep = _selectedTool.ReferenceVoltage / Math.Pow(2, _selectedTool.BitResolution);
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplySamplingRate()
        {
            if (_selectedTool != null)
            {
                _selectedTool.SamplingRate = ParseEngineering(_txtSamplingRate.Text, _selectedTool.SamplingRate, "Hz");
                _txtSamplingRate.Text = FormatEngineering(_selectedTool.SamplingRate, "Hz");
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyReferenceVoltage()
        {
            if (_selectedTool != null)
            {
                double v = ParseEngineering(_txtReferenceVoltage.Text, _selectedTool.ReferenceVoltage, "V");
                if (v <= 0.0 || double.IsNaN(v) || double.IsInfinity(v))
                {
                    MessageBox.Show("Опорное напряжение должно быть больше нуля.",
                        "Некорректный параметр АЦП", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    _txtReferenceVoltage.Text = FormatEngineering(_selectedTool.ReferenceVoltage, "V");
                    return;
                }
                _selectedTool.ReferenceVoltage = v;
                _txtReferenceVoltage.Text = FormatEngineering(_selectedTool.ReferenceVoltage, "V");
                _selectedTool.QuantizationStep = _selectedTool.ReferenceVoltage / Math.Pow(2, _selectedTool.BitResolution);
                ParametersChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        private void ApplyPositiveAdc2(TextBox box, string unit, string title, Action<double> assign)
        {
            if (_selectedTool == null || _selectedTool.Type != ToolType.ADC2) return;
            double current = 0;
            if (box == _txtAdc2Rho) current = _selectedTool.Adc2Rho;
            else if (box == _txtAdc2C) current = _selectedTool.Adc2C;
            else if (box == _txtAdc2R) current = _selectedTool.Adc2R;
            else current = _selectedTool.Adc2L;

            double v = ParseEngineering(box.Text, current, unit);
            if (v <= 0.0 || double.IsNaN(v) || double.IsInfinity(v))
            {
                MessageBox.Show(title + " должно быть больше нуля.",
                    "Некорректный параметр АЦП 2", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                box.Text = FormatEngineering(current, unit);
                return;
            }
            assign(v);
            box.Text = FormatEngineering(v, unit);
            if (_selectedTool.Adc2Kernel != null) _selectedTool.Adc2Kernel.Reset();
            ParametersChanged?.Invoke(this, EventArgs.Empty);
        }

        private void ApplyAdc2Rho() => ApplyPositiveAdc2(_txtAdc2Rho, "Ω", "ρ", v => _selectedTool.Adc2Rho = v);
        private void ApplyAdc2C() => ApplyPositiveAdc2(_txtAdc2C, "F", "C", v => _selectedTool.Adc2C = v);
        private void ApplyAdc2R() => ApplyPositiveAdc2(_txtAdc2R, "Ω", "R", v => _selectedTool.Adc2R = v);
        private void ApplyAdc2L() => ApplyPositiveAdc2(_txtAdc2L, "H", "L", v => _selectedTool.Adc2L = v);

        // ============ UI ВСПОМОГАТЕЛЬНЫЕ МЕТОДЫ ============

        private Panel CreateBlockPanel(string title, int blockId)
        {
            var panel = new Panel
            {
                Width = 270,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(0, 0, 0, 10),
                Padding = new Padding(0)
            };

            var headerPanel = new Panel
            {
                Width = panel.Width - 2,
                Height = 40,
                BackColor = Color.FromArgb(52, 58, 64),
                Location = new Point(0, 0)
            };

            var titleLabel = new Label
            {
                Text = title,
                Location = new Point(8, 10),
                Size = new Size(140, 22),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };

            var idLabel = new Label
            {
                Text = $"ID: {blockId}",
                Location = new Point(155, 12),
                Size = new Size(105, 20),
                Font = new Font("Segoe UI", 8, FontStyle.Bold),
                ForeColor = Color.FromArgb(255, 200, 100),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight
            };

            headerPanel.Controls.Add(titleLabel);
            headerPanel.Controls.Add(idLabel);
            panel.Controls.Add(headerPanel);
            return panel;
        }

        private void AddParameter(Panel panel, string labelText, Control control, ref int yPosition)
        {
            var label = new Label
            {
                Text = labelText,
                Location = new Point(10, yPosition),
                Size = new Size(170, 28),
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(52, 58, 64),
                BackColor = Color.White
            };
            control.Location = new Point(185, yPosition);
            control.Width = 75;
            control.Visible = true;
            panel.Controls.Add(label);
            panel.Controls.Add(control);
            yPosition += 35;
        }

        private void AddLabel(Panel panel, Label label, ref int yPosition)
        {
            label.Location = new Point(10, yPosition);
            label.Width = 250;
            label.Visible = true;
            panel.Controls.Add(label);
            yPosition += 25;
        }

        private void AddButton(Panel panel, Button button, ref int yPosition)
        {
            button.Location = new Point(10, yPosition);
            button.Width = 250;
            button.Height = 30;
            button.Visible = true;
            panel.Controls.Add(button);
            yPosition += 38;
        }

        private void ClearAllBlocks()
        {
            _mainPanel.Controls.Clear();
        }

        private bool IsCurrentField(Control field)
        {
            for (Control parent = field; parent != null; parent = parent.Parent)
                if (object.ReferenceEquals(parent, _mainPanel)) return true;
            return false;
        }

        private void CommitCurrentInputs()
        {
            if (IsCurrentField(_txtValueA)) ApplyValueA();
            if (IsCurrentField(_txtValueB)) ApplyValueB();
            if (IsCurrentField(_txtChartPoints)) ApplyChartPoints();
            if (IsCurrentField(_txtFrequency)) ApplyFrequency();
            if (IsCurrentField(_txtAmplitude)) ApplyAmplitude();
            if (IsCurrentField(_txtDelay)) ApplyDelay();
            if (IsCurrentField(_txtSignalDuration)) ApplySignalDuration();
            if (IsCurrentField(_txtPhase)) ApplyPhase();
            if (IsCurrentField(_txtStepDuration)) ApplyStepDuration();
            if (IsCurrentField(_txtRiseTime)) ApplyRiseTime();
            if (IsCurrentField(_txtFallTime)) ApplyFallTime();
            if (IsCurrentField(_txtGain)) ApplyGain();
            if (IsCurrentField(_txtEffectiveArea)) ApplyEffectiveArea();
            if (IsCurrentField(_txtDistance)) ApplyDistance();
            if (IsCurrentField(_txtAttenuation)) ApplyAttenuation();
            if (IsCurrentField(_txtRadarCrossSection)) ApplyRadarCrossSection();
            if (IsCurrentField(_txtTimeConstant)) ApplyTimeConstant();
            if (IsCurrentField(_txtBitResolution)) ApplyBitResolution();
            if (IsCurrentField(_txtSamplingRate)) ApplySamplingRate();
            if (IsCurrentField(_txtReferenceVoltage)) ApplyReferenceVoltage();
            if (IsCurrentField(_txtAdc2Rho)) ApplyAdc2Rho();
            if (IsCurrentField(_txtAdc2C)) ApplyAdc2C();
            if (IsCurrentField(_txtAdc2R)) ApplyAdc2R();
            if (IsCurrentField(_txtAdc2L)) ApplyAdc2L();
            if (IsCurrentField(_txtStepSize)) ApplyStepSize();
        }
        private string GetBlockTitle(MathTool tool)
        {
            if (tool.Type == ToolType.FeedbackDelay) return "Обратная связь (n-1)";
            if (tool.Type == ToolType.Operation)
            {
                switch (tool.Operation)
                {
                    case MathOperation.Addition: return "➕ Сложение";
                    case MathOperation.Subtraction: return "➖ Вычитание";
                    case MathOperation.Multiplication: return "✖️ Умножение";
                    case MathOperation.Division: return "➗ Деление";
                    case MathOperation.Integrator: return "∫ Интегратор";
                    case MathOperation.Differentiator: return "d/dt Дифференциатор";
                    case MathOperation.Interpolator: return "f(x) Интерполятор";
                    case MathOperation.FileIO: return "📁 Файловый ввод/вывод";
                    default: return "Математическая операция";
                }
            }
            switch (tool.Type)
            {
                case ToolType.Generator:
                    switch (tool.Waveform)
                    {
                        case GeneratorWaveform.Trapezoid: return "▰ Трапециевидный сигнал";
                        case GeneratorWaveform.Square: return "▮ Меандр";
                        case GeneratorWaveform.Sawtooth: return "△ Треугольный импульс";
                        case GeneratorWaveform.Step: return "Единичный сигнал";
                        case GeneratorWaveform.Constant: return "Постоянный сигнал";
                        default: return "📈 Генератор синусоиды";
                    }
                case ToolType.Chart: return "📊 График";
                case ToolType.CombinedChart: return "Объединение графиков";
                case ToolType.Amplifier: return "🔊 Усилитель";
                case ToolType.Antenna: return "📡 Антенна";
                case ToolType.TransmittingAntenna: return "Передающая антенна";
                case ToolType.ReceivingAntenna: return "Принимающая антенна";
                case ToolType.Channel: return "🌐 Канал связи";
                case ToolType.ProbingObject: return "Объект зондирования";
                case ToolType.Object: return "🎯 Объект (РЛС)";
                case ToolType.ADC: return "🔢 АЦП";
                case ToolType.ADC2: return "АЦП 2-го порядка";
                case ToolType.NonlinearFirstOrderFilter:
                    return "Нелинейная инерционная модель первого порядка";                case ToolType.SubSystem: return "🧩 Подсистема";
                default: return "Блок";
            }
        }

        public void SetSelectedTool(MathTool tool)
        {
            if (!object.ReferenceEquals(_selectedTool, tool) && _selectedTool != null)
            {
                // Commit visible fields to the previously selected block.
                CommitCurrentInputs();
            }

            _switchingBlock = true;
            try
            {
            _selectedTool = tool;
            ClearAllBlocks();
            if (tool == null) { this.Visible = false; return; }
            this.Visible = true;

            string title = GetBlockTitle(tool);
            var blockPanel = CreateBlockPanel(title, tool.BlockId);
            int yPos = 50;

            if (tool.Type == ToolType.Generator && tool.Waveform == GeneratorWaveform.Constant)
            {
                _txtAmplitude.Text = FormatEngineering(tool.Amplitude);
                AddParameter(blockPanel, "Постоянное значение:", _txtAmplitude, ref yPos);
            }
            else if (tool.Type == ToolType.Operation && tool.Operation != MathOperation.FileIO &&
                tool.Operation != MathOperation.Integrator && tool.Operation != MathOperation.Differentiator &&
                tool.Operation != MathOperation.Interpolator)
            {
                _txtValueA.Text = FormatEngineering(tool.CustomValueA);
                _txtValueB.Text = FormatEngineering(tool.CustomValueB);
                AddParameter(blockPanel, "Значение A:", _txtValueA, ref yPos);
                AddParameter(blockPanel, "Значение B:", _txtValueB, ref yPos);
            }

            // Дифференциатор
            else if (tool.Type == ToolType.Operation && (tool.Operation == MathOperation.Integrator || tool.Operation == MathOperation.Differentiator))
            {
                _txtValueA.Text = FormatEngineering(tool.CustomValueA);
                _txtValueB.Text = FormatEngineering(tool.CustomValueB);
                _txtStepSize.Text = FormatEngineering(tool.StepSize, "s");
                AddParameter(blockPanel, "Значение A:", _txtValueA, ref yPos);
                AddParameter(blockPanel, "Значение B:", _txtValueB, ref yPos);
                if (tool.Operation == MathOperation.Differentiator)
                    AddParameter(blockPanel, "Шаг (с):", _txtStepSize, ref yPos);
            }

            // Интерполятор
            else if (tool.Type == ToolType.Operation && tool.Operation == MathOperation.Interpolator)
            {
                _txtValueA.Text = FormatEngineering(tool.CustomValueA);
                _txtValueB.Text = FormatEngineering(tool.CustomValueB);
                AddParameter(blockPanel, "Значение A:", _txtValueA, ref yPos);
                AddParameter(blockPanel, "Значение B:", _txtValueB, ref yPos);

                // Поле для количества точек (простое и понятное)
                var txtPointsCount = new TextBox
                {
                    Text = (tool.InterpolationPoints?.Count ?? 0).ToString(),
                    Location = new Point(185, yPos),
                    Width = 75,
                    BackColor = Color.White,
                    ForeColor = Color.Black,
                    BorderStyle = BorderStyle.FixedSingle
                };

                var lblPoints = new Label
                {
                    Text = "Количество точек:",
                    Location = new Point(10, yPos),
                    Size = new Size(170, 28),
                    Font = new Font("Segoe UI", 9),
                    ForeColor = Color.FromArgb(52, 58, 64),
                    BackColor = Color.White
                };

                txtPointsCount.Leave += (s, e) =>
                {
                    if (int.TryParse(txtPointsCount.Text, out int newCount) && newCount >= 0 && newCount <= 1000)
                    {
                        var points = tool.InterpolationPoints;
                        if (points == null)
                        {
                            tool.InterpolationPoints = new List<System.Drawing.PointF>();
                            points = tool.InterpolationPoints;
                        }

                        if (newCount > points.Count)
                        {
                            // Генерируем равномерно распределённые точки (синусоида по умолчанию)
                            Random rand = new Random();
                            while (points.Count < newCount)
                            {
                                if (points.Count == 0)
                                {
                                    points.Add(new System.Drawing.PointF(0, 0));
                                }
                                else
                                {
                                    float lastX = points.Last().X;
                                    points.Add(new System.Drawing.PointF(lastX + 0.5f, (float)Math.Sin(lastX + 0.5f)));
                                }
                            }
                        }
                        else if (newCount < points.Count)
                        {
                            points.RemoveRange(newCount, points.Count - newCount);
                        }
                        txtPointsCount.Text = points.Count.ToString();
                        ParametersChanged?.Invoke(this, EventArgs.Empty);
                    }
                    else
                    {
                        txtPointsCount.Text = tool.InterpolationPoints?.Count.ToString() ?? "0";
                    }
                };

                blockPanel.Controls.Add(lblPoints);
                blockPanel.Controls.Add(txtPointsCount);
                yPos += 35;

                // Подсказка для пользователя
                var hintLabel = new Label
                {
                    Text = "Точки генерируются автоматически\n(синусоида)",
                    Location = new Point(10, yPos),
                    Width = 250,
                    Height = 35,
                    Font = new Font("Segoe UI", 7, FontStyle.Italic),
                    ForeColor = Color.FromArgb(108, 117, 125),
                    BackColor = Color.White
                };
                blockPanel.Controls.Add(hintLabel);
                yPos += 40;
            }

            // ????
            else if (tool.Type == ToolType.NonlinearFirstOrderFilter)
            {
                var filesTitle = new Label
                {
                    Text = "Характеристики модели (.txt)",
                    Location = new Point(10, yPos),
                    Width = 250,
                    Height = 24,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = Color.FromArgb(52, 58, 64),
                    BackColor = Color.White
                };

                blockPanel.Controls.Add(filesTitle);
                yPos += 28;

                var kvhButton = new Button
                {
                    Text = "Выбрать КВХ .txt",
                    Location = new Point(10, yPos),
                    Width = 120,
                    Height = 34,
                    BackColor = Color.FromArgb(0, 120, 212),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };

                kvhButton.FlatAppearance.BorderSize = 0;

                var vahButton = new Button
                {
                    Text = "Выбрать ВАХ .txt",
                    Location = new Point(140, yPos),
                    Width = 120,
                    Height = 34,
                    BackColor = Color.FromArgb(0, 120, 212),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat
                };

                vahButton.FlatAppearance.BorderSize = 0;

                blockPanel.Controls.Add(kvhButton);
                blockPanel.Controls.Add(vahButton);

                yPos += 38;

                var kvhInfo = new Label
                {
                    Text = BuildCharacteristicFileInfo(
                        "КВХ",
                        tool.FilterKVHFilePath,
                        tool.FilterKVH?.Count ?? 0),
                    Location = new Point(10, yPos),
                    Width = 120,
                    Height = 48,
                    Font = new Font("Segoe UI", 7),
                    ForeColor = Color.FromArgb(80, 80, 80),
                    BackColor = Color.White,
                    AutoEllipsis = true
                };

                var vahInfo = new Label
                {
                    Text = BuildCharacteristicFileInfo(
                        "ВАХ",
                        tool.FilterVAHFilePath,
                        tool.FilterVAH?.Count ?? 0),
                    Location = new Point(140, yPos),
                    Width = 120,
                    Height = 48,
                    Font = new Font("Segoe UI", 7),
                    ForeColor = Color.FromArgb(80, 80, 80),
                    BackColor = Color.White,
                    AutoEllipsis = true
                };

                blockPanel.Controls.Add(kvhInfo);
                blockPanel.Controls.Add(vahInfo);

                yPos += 54;

                var hintLabel = new Label
                {
                    Text =
                        "КВХ: столбцы q, U\n" +
                        "ВАХ: столбцы I, U (при загрузке преобразуется в U → I)",
                    Location = new Point(10, yPos),
                    Width = 250,
                    Height = 44,
                    Font = new Font("Segoe UI", 7, FontStyle.Italic),
                    ForeColor = Color.FromArgb(108, 117, 125),
                    BackColor = Color.White
                };

                blockPanel.Controls.Add(hintLabel);
                yPos += 48;

                kvhButton.Click += (s, e) =>
                {
                    string filePath = SelectCharacteristicFile("КВХ");

                    if (string.IsNullOrEmpty(filePath))
                        return;

                    try
                    {
                        var points =
                            LoadCharacteristicFromTxt(
                                filePath,
                                false);

                        tool.FilterKVH = points;
                        tool.FilterKVHFilePath = filePath;

                        ParametersChanged?.Invoke(
                            this,
                            EventArgs.Empty);

                        SetSelectedTool(tool);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            ex.Message,
                            "Ошибка загрузки КВХ",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                };

                vahButton.Click += (s, e) =>
                {
                    string filePath = SelectCharacteristicFile("ВАХ");

                    if (string.IsNullOrEmpty(filePath))
                        return;

                    try
                    {
                        var points =
                            LoadCharacteristicFromTxt(
                                filePath,
                                true);

                        tool.FilterVAH = points;
                        tool.FilterVAHFilePath = filePath;

                        ParametersChanged?.Invoke(
                            this,
                            EventArgs.Empty);

                        SetSelectedTool(tool);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            ex.Message,
                            "Ошибка загрузки ВАХ",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                    }
                };
            }
            else if (tool.Type == ToolType.CombinedChart)
            {
                var info = new Label {
                    Text = "Двойной щелчок по блоку — выбрать графики и открыть общий график.",
                    Location = new Point(10, yPos), Size = new Size(245, 70),
                    ForeColor = Color.FromArgb(52, 58, 64), BackColor = Color.White
                };
                blockPanel.Controls.Add(info);
                yPos += 75;
            }
            else if (tool.Type == ToolType.Chart)
            {
                _txtChartPoints.Text = tool.MaxHistorySize.ToString();
                AddParameter(blockPanel, "Точек истории:", _txtChartPoints, ref yPos);
            }

            // Генератор
            else if (tool.Type == ToolType.Generator)
            {
                _txtAmplitude.Text =
                    FormatEngineering(
                        tool.Amplitude,
                        "V");

                _txtDelay.Text =
                    FormatEngineering(
                        tool.Delay,
                        "s");

                _txtSignalDuration.Text =
                    FormatEngineering(
                        tool.SignalDuration,
                        "s");

                AddParameter(
                    blockPanel,
                    "Амплитуда (В):",
                    _txtAmplitude,
                    ref yPos);

                AddParameter(
                    blockPanel,
                    "Задержка:",
                    _txtDelay,
                    ref yPos);

                AddParameter(
                    blockPanel,
                    "Длительность сигнала:",
                    _txtSignalDuration,
                    ref yPos);

                // Только синусоида остаётся периодической.
                if (tool.Waveform == GeneratorWaveform.Sine)
                {
                    _txtFrequency.Text =
                        FormatEngineering(
                            tool.Frequency,
                            "Hz");

                    _txtPhase.Text =
                        FormatEngineering(
                            tool.Phase,
                            "°");

                    AddParameter(
                        blockPanel,
                        "Частота (Гц):",
                        _txtFrequency,
                        ref yPos);

                    AddParameter(
                        blockPanel,
                        "Фаза (град):",
                        _txtPhase,
                        ref yPos);
                }
                else if (
                    tool.Waveform ==
                        GeneratorWaveform.Trapezoid ||
                    tool.Waveform ==
                        GeneratorWaveform.Square ||
                    tool.Waveform ==
                        GeneratorWaveform.Sawtooth)
                {
                    _txtRiseTime.Text =
                        FormatEngineering(
                            tool.RiseTime,
                            "s");

                    _txtFallTime.Text =
                        FormatEngineering(
                            tool.FallTime,
                            "s");

                    AddParameter(
                        blockPanel,
                        "Фронт нарастания:",
                        _txtRiseTime,
                        ref yPos);

                    AddParameter(
                        blockPanel,
                        "Фронт спада:",
                        _txtFallTime,
                        ref yPos);
                }


            }
            // Усилитель
            else if (tool.Type == ToolType.Amplifier)
            {
                _txtGain.Text = FormatEngineering(tool.Gain);
                AddParameter(blockPanel, "Коэффициент усиления:", _txtGain, ref yPos);
            }

            else if (tool.Type == ToolType.TransmittingAntenna || tool.Type == ToolType.ReceivingAntenna)
            {
                var resistance = CreateEngineeringTextBox(FormatEngineering(tool.AntennaResistance));
                resistance.Leave += (s, e) =>
                {
                    double v = ParseEngineering(resistance.Text, tool.AntennaResistance, "Ω");
                    if (v > 0 && !double.IsInfinity(v) && !double.IsNaN(v)) tool.AntennaResistance = v;
                    resistance.Text = FormatEngineering(tool.AntennaResistance);
                    ParametersChanged?.Invoke(this, EventArgs.Empty);
                };
                AddParameter(blockPanel, "Сопротивление (Ом):", resistance, ref yPos);
                var info = new Label { Location = new Point(10, yPos), Width = 250, Height = 44,
                    Text = string.IsNullOrEmpty(tool.AntennaCharacteristicPath) ? "H(f) = 1 (тестовый режим)" : System.IO.Path.GetFileName(tool.AntennaCharacteristicPath), AutoEllipsis = true };
                blockPanel.Controls.Add(info); yPos += 48;
                var load = new Button { Text = "Загрузить f; Re; Im", Location = new Point(10, yPos), Width = 155, Height = 30 };
                var reset = new Button { Text = "H = 1", Location = new Point(170, yPos), Width = 80, Height = 30 };
                blockPanel.Controls.Add(load); blockPanel.Controls.Add(reset); yPos += 35;
                load.Click += (s, e) =>
                {
                    using (var dlg = new OpenFileDialog { Filter = "Характеристика (*.txt;*.csv)|*.txt;*.csv|Все файлы|*.*" })
                    {
                        if (dlg.ShowDialog() != DialogResult.OK) return;
                        try
                        {
                            MathApp.Core.AntennaCharacteristic.Load(dlg.FileName);
                            tool.AntennaCharacteristicPath = dlg.FileName;
                            info.Text = System.IO.Path.GetFileName(dlg.FileName);
                            ParametersChanged?.Invoke(this, EventArgs.Empty);
                        }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "Характеристика антенны", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                reset.Click += (s, e) => { tool.AntennaCharacteristicPath = ""; info.Text = "H(f) = 1 (тестовый режим)"; ParametersChanged?.Invoke(this, EventArgs.Empty); };
                var hint = new Label { Location = new Point(10, yPos), Width = 250, Height = 40,
                    Text = "Формат: f (Гц); Re; Im. От 0 до Fs/2. Шаг моделирования — глобальный." };
                blockPanel.Controls.Add(hint); yPos += 45;
            }
            // Антенна
            else if (tool.Type == ToolType.Antenna)
            {
                _txtGain.Text = FormatEngineering(tool.Gain);
                _txtEffectiveArea.Text = FormatEngineering(tool.EffectiveArea, "m²");
                AddParameter(blockPanel, "Усиление (дБ):", _txtGain, ref yPos);
                AddParameter(blockPanel, "Эффективная площадь (м²):", _txtEffectiveArea, ref yPos);
            }

            // Канал
            else if (tool.Type == ToolType.Channel)
            {
                _txtDistance.Text = FormatEngineering(tool.Distance, "m");
                _txtAttenuation.Text = FormatEngineering(tool.Attenuation, "dB/m");
                AddParameter(blockPanel, "Расстояние (м):", _txtDistance, ref yPos);
                AddParameter(blockPanel, "Затухание (дБ/м):", _txtAttenuation, ref yPos);
            }

            // Нелинейное рассеяние по модели разработчика.
            else if (tool.Type == ToolType.ProbingObject)
            {
                var parameters = new Label { Location = new Point(10, yPos), Width = 250, Height = 62,
                    Text = "τ = 0,57 нс; a₂ = 3,72e-5\nОпорная Fs = 16 ГГц\nВход: e(t), В/м; выход: εm(t), В" };
                blockPanel.Controls.Add(parameters); yPos += 65;
                var info = new Label { Location = new Point(10, yPos), Width = 250, Height = 38,
                    Text = string.IsNullOrEmpty(tool.ProbingCharacteristicPath) ? "Hn: встроенная Hnn.txt" : System.IO.Path.GetFileName(tool.ProbingCharacteristicPath), AutoEllipsis = true };
                blockPanel.Controls.Add(info); yPos += 40;
                var load = new Button { Text = "Загрузить Hn", Location = new Point(10, yPos), Width = 120, Height = 30 };
                var reset = new Button { Text = "Исходная Hn", Location = new Point(135, yPos), Width = 120, Height = 30 };
                blockPanel.Controls.Add(load); blockPanel.Controls.Add(reset); yPos += 34;
                load.Click += (s, e) =>
                {
                    using (var dlg = new OpenFileDialog { Filter = "Характеристика (*.txt;*.csv)|*.txt;*.csv|Все файлы (*.*)|*.*" })
                    {
                        if (dlg.ShowDialog() != DialogResult.OK) return;
                        try
                        {
                            new MathApp.Core.ProbingObject(dlg.FileName);
                            tool.ProbingCharacteristicPath = dlg.FileName;
                            info.Text = System.IO.Path.GetFileName(dlg.FileName);
                            ParametersChanged?.Invoke(this, EventArgs.Empty);
                        }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "Характеристика объекта", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                    }
                };
                reset.Click += (s, e) => { tool.ProbingCharacteristicPath = ""; info.Text = "Hn: встроенная Hnn.txt"; ParametersChanged?.Invoke(this, EventArgs.Empty); };
                var hint = new Label { Location = new Point(10, yPos), Width = 250, Height = 66,
                    Text = "Hn: Re; Im на равномерной сетке 0–8 ГГц. Для эталона: Fs = 16 ГГц, окно 512 нс. График — временной." };
                blockPanel.Controls.Add(hint); yPos += 70;
            }

            // Объект
            else if (tool.Type == ToolType.Object)
            {
                _txtRadarCrossSection.Text = FormatEngineering(tool.RadarCrossSection, "m²");
                _txtTimeConstant.Text = FormatEngineering(tool.TimeConstant, "s");
                AddParameter(blockPanel, "ЭПР (м²):", _txtRadarCrossSection, ref yPos);
                AddParameter(blockPanel, "Постоянная времени (с):", _txtTimeConstant, ref yPos);
            }

            // АЦП
            else if (tool.Type == ToolType.ADC)
            {
                _txtBitResolution.Text = tool.BitResolution.ToString();
                _txtSamplingRate.Text = FormatEngineering(tool.SamplingRate, "Hz");
                _txtReferenceVoltage.Text = FormatEngineering(tool.ReferenceVoltage, "V");
                AddParameter(blockPanel, "Разрядность (бит):", _txtBitResolution, ref yPos);
                AddParameter(blockPanel, "Частота (Гц):", _txtSamplingRate, ref yPos);
                AddParameter(blockPanel, "Опорное напряжение (В):", _txtReferenceVoltage, ref yPos);
            }

            else if (tool.Type == ToolType.ADC2)
            {
                _txtBitResolution.Text = tool.BitResolution.ToString();
                _txtReferenceVoltage.Text = FormatEngineering(tool.ReferenceVoltage, "V");
                _txtAdc2Rho.Text = FormatEngineering(tool.Adc2Rho, "Ω");
                _txtAdc2C.Text = FormatEngineering(tool.Adc2C, "F");
                _txtAdc2R.Text = FormatEngineering(tool.Adc2R, "Ω");
                _txtAdc2L.Text = FormatEngineering(tool.Adc2L, "H");
                AddParameter(blockPanel, "Разрядность (бит):", _txtBitResolution, ref yPos);
                AddParameter(blockPanel, "Опорное напряжение (В):", _txtReferenceVoltage, ref yPos);
                AddParameter(blockPanel, "ρ (Ом):", _txtAdc2Rho, ref yPos);
                AddParameter(blockPanel, "C (Ф):", _txtAdc2C, ref yPos);
                AddParameter(blockPanel, "R (Ом):", _txtAdc2R, ref yPos);
                AddParameter(blockPanel, "L (Гн):", _txtAdc2L, ref yPos);
            }

            // Подсистема
            else if (tool.Type == ToolType.SubSystem)
            {
                var infoLabel = new Label { Text = $"Входов: {tool.SubSystemData?.InputPorts?.Count ?? 0} | Выходов: {tool.SubSystemData?.OutputPorts?.Count ?? 0}", Location = new Point(10, yPos), Width = 250, Height = 25, Font = new Font("Segoe UI", 9), ForeColor = Color.FromArgb(52, 58, 64), BackColor = Color.White };
                blockPanel.Controls.Add(infoLabel);
                yPos += 35;
                var hintLabel = new Label { Text = "💡 Двойной клик для редактирования", Location = new Point(10, yPos), Width = 250, Height = 25, Font = new Font("Segoe UI", 8, FontStyle.Italic), ForeColor = Color.FromArgb(108, 117, 125), BackColor = Color.White };
                blockPanel.Controls.Add(hintLabel);
                yPos += 30;
            }

            // Математические операции
            else if (tool.Type == ToolType.Operation && tool.Operation == MathOperation.FileIO)
            {
                _cmbFileMode.SelectedIndex = tool.IsReading ? 0 : 1;
                _lblInputFile.Text = $"Файл: {System.IO.Path.GetFileName(tool.InputFilePath)}";
                _lblOutputFile.Text = $"Файл: {System.IO.Path.GetFileName(tool.OutputFilePath)}";
                _lblPointsCount.Text = $"Данных: {tool.FileData.Count}";
                _txtSignalDuration.Text = FormatEngineering(tool.SignalDuration, "s");
                AddParameter(blockPanel, "Длительность сигнала:", _txtSignalDuration, ref yPos);
                AddParameter(blockPanel, "Режим работы:", _cmbFileMode, ref yPos);
                AddLabel(blockPanel, _lblInputFile, ref yPos);
                AddLabel(blockPanel, _lblOutputFile, ref yPos);
                AddLabel(blockPanel, _lblPointsCount, ref yPos);
                AddButton(blockPanel, _btnSelectInputFile, ref yPos);
                AddButton(blockPanel, _btnSelectOutputFile, ref yPos);
                AddButton(blockPanel, _btnExportResult, ref yPos);
                UpdateFileModeVisibility();
            }

            blockPanel.Height = yPos + 15;
            _mainPanel.Controls.Add(blockPanel);
            }
            finally
            {
                _switchingBlock = false;
            }
        }

        private void UpdateFileModeVisibility()
        {
            if (_selectedTool == null) return;
            bool isReading = _cmbFileMode.SelectedIndex == 0;
            _selectedTool.IsReading = isReading;
            _btnSelectInputFile.Visible = isReading;
            _lblInputFile.Visible = isReading;
            _btnSelectOutputFile.Visible = !isReading;
            _btnExportResult.Visible = !isReading;
            _lblOutputFile.Visible = !isReading;
        }

        private void SelectInputFile()
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Filter = "Текстовые файлы (*.txt)|*.txt|CSV файлы (*.csv)|*.csv|Все файлы (*.*)|*.*";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _selectedTool.InputFilePath = dialog.FileName;
                    _lblInputFile.Text = $"Файл: {System.IO.Path.GetFileName(dialog.FileName)}";
                    LoadFileData();
                }
            }
        }

        private void SelectOutputFile()
        {
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV файлы (*.csv)|*.csv|Текстовые файлы (*.txt)|*.txt";
                dialog.FileName = $"result_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    _selectedTool.OutputFilePath = dialog.FileName;
                    _lblOutputFile.Text = $"Файл: {System.IO.Path.GetFileName(dialog.FileName)}";
                }
            }
        }

        private void LoadFileData()
        {
            try
            {
                _selectedTool.FileData.Clear();
                string[] lines = System.IO.File.ReadAllLines(_selectedTool.InputFilePath);
                foreach (string line in lines)
                {
                    string trimmed = line.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;
                    string[] parts = trimmed.Split(new char[] { ',', ';', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string part in parts)
                        if (double.TryParse(part, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double value))
                            _selectedTool.FileData.Add(value);
                }
                _selectedTool.CurrentFileIndex = 0;
                _lblPointsCount.Text = $"Данных: {_selectedTool.FileData.Count} значений";
                UpdateConnectedGraph();
                MessageBox.Show($"Загружено {_selectedTool.FileData.Count} значений", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }

        private void ExportResult()
        {
            if (_selectedTool?.FileData.Count == 0) { MessageBox.Show("Нет данных для экспорта.", "Информация", MessageBoxButtons.OK, MessageBoxIcon.Information); return; }
            using (var dialog = new SaveFileDialog())
            {
                dialog.Filter = "CSV файлы (*.csv)|*.csv";
                dialog.FileName = $"export_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
                if (dialog.ShowDialog() == DialogResult.OK)
                {
                    using (var writer = new System.IO.StreamWriter(dialog.FileName))
                    {
                        writer.WriteLine("Index,Value");
                        for (int i = 0; i < _selectedTool.FileData.Count; i++)
                            writer.WriteLine($"{i},{_selectedTool.FileData[i].ToString(System.Globalization.CultureInfo.InvariantCulture)}");
                    }
                    MessageBox.Show($"Сохранено {_selectedTool.FileData.Count} точек", "Успех", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void UpdateConnectedGraph()
        {
            var form = Application.OpenForms.OfType<Form1>().FirstOrDefault();
            if (form != null && _selectedTool != null) form.LoadStaticFileData(_selectedTool.Id);
        }

        public void ApplyChanges(MathTool tool) { }
    
        private string SelectCharacteristicFile(string characteristicName)
        {
            using (var dialog = new OpenFileDialog())
            {
                dialog.Title =
                    "Выберите файл " + characteristicName;

                dialog.Filter =
                    "Текстовые файлы (*.txt)|*.txt|" +
                    "Все файлы (*.*)|*.*";

                dialog.Multiselect = false;
                dialog.CheckFileExists = true;

                if (dialog.ShowDialog() == DialogResult.OK)
                    return dialog.FileName;
            }

            return null;
        }

        private string BuildCharacteristicFileInfo(
            string name,
            string filePath,
            int pointCount)
        {
            string fileName =
                string.IsNullOrWhiteSpace(filePath)
                    ? "файл не выбран"
                    : System.IO.Path.GetFileName(filePath);

            return
                name + ": " +
                fileName +
                Environment.NewLine +
                "точек: " +
                pointCount;
        }

        /// <summary>
        /// Загружает двухколоночную характеристику из TXT.
        ///
        /// КВХ:
        ///   столбец 1 = q
        ///   столбец 2 = U
        ///   => X=q, Y=U
        ///
        /// ВАХ:
        ///   исходный файл:
        ///   столбец 1 = I
        ///   столбец 2 = U
        ///
        ///   модель использует U -> I,
        ///   поэтому => X=U, Y=I.
        /// </summary>
        private List<FilterPoint> LoadCharacteristicFromTxt(
            string filePath,
            bool isVah)
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("Путь к файлу не задан.");

            if (!System.IO.File.Exists(filePath))
                throw new System.IO.FileNotFoundException(
                    "Файл не найден.",
                    filePath);

            var points =
                new List<FilterPoint>();

            string[] lines =
                System.IO.File.ReadAllLines(filePath);

            for (int lineIndex = 0;
                 lineIndex < lines.Length;
                 lineIndex++)
            {
                string line =
                    lines[lineIndex]?.Trim();

                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("#") ||
                    line.StartsWith("//"))
                {
                    continue;
                }

                string[] parts =
                    System.Text.RegularExpressions.Regex.Split(
                        line,
                        @"[\t ;]+")
                    .Where(p => !string.IsNullOrWhiteSpace(p))
                    .ToArray();

                if (parts.Length < 2)
                {
                    throw new InvalidOperationException(
                        $"Строка {lineIndex + 1}: " +
                        "ожидалось два числовых столбца.");
                }

                if (!EngineeringParser.TryParse(
                        parts[0],
                        out double first) ||
                    !EngineeringParser.TryParse(
                        parts[1],
                        out double second))
                {
                    throw new InvalidOperationException(
                        $"Строка {lineIndex + 1}: " +
                        "не удалось прочитать два числа.");
                }

                if (double.IsNaN(first) ||
                    double.IsInfinity(first) ||
                    double.IsNaN(second) ||
                    double.IsInfinity(second))
                {
                    throw new InvalidOperationException(
                        $"Строка {lineIndex + 1}: " +
                        "недопустимое числовое значение.");
                }

                if (isVah)
                {
                    // В файле ВАХ: I, U.
                    // В модели нужно U -> I.
                    points.Add(
                        new FilterPoint(
                            second,
                            first));
                }
                else
                {
                    // КВХ: q, U.
                    points.Add(
                        new FilterPoint(
                            first,
                            second));
                }
            }

            if (points.Count < 2)
            {
                throw new InvalidOperationException(
                    "Характеристика должна содержать минимум 2 точки.");
            }

            points =
                points
                    .OrderBy(p => p.X)
                    .ToList();

            for (int i = 1;
                 i < points.Count;
                 i++)
            {
                if (points[i].X <= points[i - 1].X)
                {
                    throw new InvalidOperationException(
                        "Значения X в характеристике " +
                        "должны быть уникальными.");
                }
            }

            return points;
        }
}
}


