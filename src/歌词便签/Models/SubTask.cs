using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace 歌词便签.Models
{
    public class SubTask : INotifyPropertyChanged
    {
        private string _content = string.Empty;
        private bool _isCompleted;

        public string Id { get; set; } = Guid.NewGuid().ToString("N");

        public string Content
        {
            get => _content;
            set
            {
                if (_content != value)
                {
                    _content = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsCompleted
        {
            get => _isCompleted;
            set
            {
                if (_isCompleted != value)
                {
                    _isCompleted = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
