using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Quantum
{
    /// <summary>
    /// Молекула на диаграмме энергий: уровни HOMO/LUMO, изображения орбиталей
    /// и служебные флаги отображения.
    /// </summary>
    public class EnergyElement : INotifyPropertyChanged
    {
        #region Внутренние переменные
        string name = "";
        EnergyLevel homo = new EnergyLevel();
        EnergyLevel lumo = new EnergyLevel();
        bool modifyed = false;
        bool hidden = false;
        bool selected = false;
        private long iD = 0;
        #endregion

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #region Свойства
        public long ID
        {
            get => iD;
            set
            {
                iD = value;
                modifyed = true;
            }
        }

        /// <summary>
        /// Название элемента
        /// </summary>
        public string Name
        {
            get => name;
            set
            {
                if (name == value) return;
                name = value;
                modifyed = true;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// Highest Occupied Molecular Orbital
        /// </summary>
        public EnergyLevel HOMO { get => homo; set => homo = value; }

        /// <summary>
        /// Lowest Unoccupied Molecular Orbital
        /// </summary>
        public EnergyLevel LUMO { get => lumo; set => lumo = value; }

        /// <summary>
        /// Энергетическая щель
        /// </summary>
        public double Gap { get => LUMO.Energy - HOMO.Energy; }

        /// <summary>
        /// Подпись щели для списка молекул.
        /// </summary>
        public string GapText => $"ΔE = {Gap:F4} эВ";

        public string GapString(byte Decimal)
        {
            return Gap.ToString($"F{Decimal}");
        }

        /// <summary>
        /// Скрыта ли молекула на диаграмме (при этом она остаётся в файле).
        /// </summary>
        public bool Hidden
        {
            get => hidden;
            set
            {
                if (hidden == value) return;
                hidden = value;
                modifyed = true;
                OnPropertyChanged();
                OnPropertyChanged(nameof(Visible));
            }
        }

        /// <summary>
        /// Удобный для привязки признак видимости молекулы.
        /// </summary>
        public bool Visible
        {
            get => !hidden;
            set => Hidden = !value;
        }

        /// <summary>
        /// Выделена ли молекула на диаграмме (не сохраняется в файл).
        /// </summary>
        public bool Selected
        {
            get => selected;
            set => selected = value;
        }

        public bool Modifyed
        {
            get => modifyed || HOMO.Modifyed || LUMO.Modifyed;
        }

        #endregion

        public void Stable()
        {
            modifyed = false;
            HOMO.Modifyed = false;
            LUMO.Modifyed = false;
        }

        public void NotifyGapChanged()
        {
            OnPropertyChanged(nameof(Gap));
            OnPropertyChanged(nameof(GapText));
        }
    }

    public class EnergyLevel
    {
        private long iD = 0;
        private double energy = 0;
        private ImageSource picture;

        public EnergyLevel()
        {
            Picture = new BitmapImage();
        }

        public long ID
        {
            get => iD;
            set
            {
                iD = value;
                Modifyed = true;
            }
        }
        public double Energy
        {
            get => energy;
            set
            {
                energy = value;
                Modifyed = true;
            }
        }
        public string EnergyString(byte Decimal)
        {
            return Energy.ToString($"F{Decimal}");
        }

        public ImageSource Picture
        {
            get => picture;
            set
            {
                picture = value;
                Modifyed = true;
            }
        }

        public void PictureFromFile(string FileName)
        {
            BitmapImage BI = new BitmapImage(new Uri(FileName, UriKind.Absolute));
            Picture = BI;
            Modifyed = true;
        }

        public bool Modifyed { get; set; } = false;
    }
}
