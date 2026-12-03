using System;

namespace MathApp.Models
{
    public enum ModelMode
    {
        Linear,
        NonLinear2,
        NonLinear1
    }

    /// <summary>
    /// Линейная интерполяция y = f(x). За пределами таблицы — крайнее значение.
    /// </summary>
    public class LookupTable
    {
        private readonly System.Collections.Generic.List<double> _x = new System.Collections.Generic.List<double>();
        private readonly System.Collections.Generic.List<double> _y = new System.Collections.Generic.List<double>();

        public int Count => _x.Count;

        public void Add(double x, double y)
        {
            _x.Add(x);
            _y.Add(y);
        }

        public void Clear()
        {
            _x.Clear();
            _y.Clear();
        }

        public void Sort()
        {
            int n = _x.Count;
            var idx = new int[n];
            for (int i = 0; i < n; i++) idx[i] = i;
            Array.Sort(idx, (a, b) => _x[a].CompareTo(_x[b]));

            var nx = new System.Collections.Generic.List<double>(n);
            var ny = new System.Collections.Generic.List<double>(n);
            for (int i = 0; i < n; i++) { nx.Add(_x[idx[i]]); ny.Add(_y[idx[i]]); }

            _x.Clear();
            _y.Clear();
            _x.AddRange(nx);
            _y.AddRange(ny);
        }

        public double Evaluate(double x)
        {
            int n = _x.Count;
            if (n == 0) return 0;
            if (n == 1) return _y[0];
            if (x <= _x[0]) return _y[0];
            if (x >= _x[n - 1]) return _y[n - 1];

            int lo = 0, hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (_x[mid] <= x) lo = mid;
                else hi = mid;
            }

            double x1 = _x[lo], y1 = _y[lo];
            double x2 = _x[hi], y2 = _y[hi];
            if (x2 == x1) return y1;
            double t = (x - x1) / (x2 - x1);
            return y1 + t * (y2 - y1);
        }
    }

    /// <summary>
    /// Аналоговое ядро АЦП 2-го порядка (нелинейный рекурсивный фильтр).
    /// Перенесено из GPO-Mikhalich007/acp2.
    /// </summary>
    public class acp2
    {
        public double Rho { get; set; }
        public double DeltaT { get; set; }
        public ModelMode Mode { get; set; } = ModelMode.Linear;

        public double C { get; set; } = 70e-12;
        public double R { get; set; } = 50.0;
        public double L { get; set; } = 90e-9;

        public LookupTable UOutTable { get; } = new LookupTable();
        public LookupTable IRLTable { get; } = new LookupTable();
        public LookupTable URTable { get; } = new LookupTable();

        public double QC { get; private set; }
        public double IC { get; private set; }
        public double UOut { get; private set; }
        public double PsiL { get; private set; }
        public double IRL { get; private set; }
        public double IIn { get; private set; }

        private double _qCPrev, _iCPrev, _psiLPrev, _iRLPrev, _uLPrev;
        private bool _firstStep;

        public acp2(double rho, double deltaT)
        {
            Rho = rho;
            DeltaT = deltaT;
        }

        public double MaxStableDeltaT =>
            (Mode == ModelMode.Linear) ? 2.0 * Math.Min(R * C, L / R) : 2e-9;

        public void Reset()
        {
            QC = IC = UOut = PsiL = IRL = IIn = 0;
            _qCPrev = _iCPrev = _psiLPrev = _iRLPrev = _uLPrev = 0;
            _firstStep = true;
        }

        public double Process(double uIn)
        {
            IIn = uIn / Rho;

            if (_firstStep)
            {
                _iCPrev = 0;
                _qCPrev = 0;
                _psiLPrev = 0;
                _iRLPrev = 0;
                _uLPrev = 0;
                _firstStep = false;
            }

            IC = IIn - _iRLPrev;
            QC = _qCPrev + DeltaT * (IC + _iCPrev) / 2.0;

            if (Mode == ModelMode.Linear)
            {
                UOut = QC / C;
                double uL = UOut - _iRLPrev * R;
                PsiL = _psiLPrev + DeltaT * (uL + _uLPrev) / 2.0;
                IRL = PsiL / L;
                _uLPrev = uL;
            }
            else if (Mode == ModelMode.NonLinear2)
            {
                UOut = UOutTable.Evaluate(QC);
                double uL = UOut - URTable.Evaluate(_iRLPrev);
                PsiL = _psiLPrev + DeltaT * (uL + _uLPrev) / 2.0;
                IRL = IRLTable.Evaluate(PsiL);
                _uLPrev = uL;
            }
            else
            {
                UOut = UOutTable.Evaluate(QC);
                IRL = URTable.Evaluate(UOut);
            }

            _iCPrev = IC;
            _qCPrev = QC;
            _iRLPrev = IRL;
            return UOut;
        }
    }
}
