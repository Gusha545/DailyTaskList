using System.ComponentModel;
using System.Text.Json.Serialization;

namespace TaskList.Models
{
    /// <summary>
    /// 一条任务记录，同时用于待办队列和已完成列表。
    /// </summary>
    public class TaskItem : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private DateTime _deadline = DateTime.Today;
        private DateTime? _completedAt;

        public Guid Id { get; set; } = Guid.NewGuid();

        public string Name
        {
            get => _name;
            set
            {
                if (_name == value) return;
                _name = value;
                OnPropertyChanged(nameof(Name));
            }
        }

        public DateTime Deadline
        {
            get => _deadline;
            set
            {
                var date = value.Date;
                if (_deadline == date) return;
                _deadline = date;
                OnPropertyChanged(nameof(Deadline));
                OnPropertyChanged(nameof(DeadlineText));
                OnPropertyChanged(nameof(RemainingDays));
                OnPropertyChanged(nameof(RemainingText));
                OnPropertyChanged(nameof(IsUrgent));
                OnPropertyChanged(nameof(IsOverdue));
            }
        }

        public DateTime? CompletedAt
        {
            get => _completedAt;
            set
            {
                if (_completedAt == value) return;
                _completedAt = value;
                OnPropertyChanged(nameof(CompletedAt));
                OnPropertyChanged(nameof(CompletedAtText));
            }
        }

        [JsonIgnore]
        public string DeadlineText => Deadline.ToString("yyyy-MM-dd");

        [JsonIgnore]
        public int RemainingDays => (Deadline.Date - DateTime.Today).Days;

        [JsonIgnore]
        public string RemainingText => RemainingDays switch
        {
            < 0 => $"已逾期 {-RemainingDays} 天",
            0 => "今天到期",
            _ => $"剩余 {RemainingDays} 天"
        };

        /// <summary>5 天及以内到期（含逾期）的任务需要提醒。</summary>
        [JsonIgnore]
        public bool IsUrgent => RemainingDays <= 5;

        [JsonIgnore]
        public bool IsOverdue => RemainingDays < 0;

        [JsonIgnore]
        public string CompletedAtText => CompletedAt?.ToString("yyyy-MM-dd HH:mm") ?? string.Empty;

        /// <summary>跨天后刷新倒计时相关显示。</summary>
        public void RefreshCountdown()
        {
            OnPropertyChanged(nameof(DeadlineText));
            OnPropertyChanged(nameof(RemainingDays));
            OnPropertyChanged(nameof(RemainingText));
            OnPropertyChanged(nameof(IsUrgent));
            OnPropertyChanged(nameof(IsOverdue));
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        private void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
