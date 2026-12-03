using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TaskList.Models;

namespace TaskList
{
    public partial class EditTaskWindow : Window
    {
        public string TaskName { get; private set; } = string.Empty;

        public DateTime TaskDeadline { get; private set; } = DateTime.Today;

        public EditTaskWindow(TaskItem task)
        {
            InitializeComponent();
            NameBox.Text = task.Name;
            DeadlinePicker.SelectedDate = task.Deadline;
            UpdateHint();

            Loaded += (_, _) =>
            {
                NameBox.Focus();
                NameBox.SelectAll();
            };
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            var name = NameBox.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, "请输入任务名称。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                NameBox.Focus();
                return;
            }

            if (DeadlinePicker.SelectedDate is not DateTime deadline)
            {
                MessageBox.Show(this, "请选择截止日期。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (deadline.Date < DateTime.Today)
            {
                MessageBox.Show(this, "截止日期不能早于今天。", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            TaskName = name;
            TaskDeadline = deadline.Date;
            DialogResult = true;
        }

        private void DeadlinePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => UpdateHint();

        private void UpdateHint()
        {
            if (HintText is null) return;

            if (DeadlinePicker.SelectedDate is not DateTime deadline)
            {
                HintText.Text = "请选择截止日期";
                HintText.Foreground = (Brush)FindResource("MutedBrush");
                return;
            }

            var days = (deadline.Date - DateTime.Today).Days;
            if (days < 0)
            {
                HintText.Text = "截止日期已过，无法保存";
                HintText.Foreground = (Brush)FindResource("DangerBrush");
            }
            else if (days == 0)
            {
                HintText.Text = "今天到期";
                HintText.Foreground = (Brush)FindResource("WarningBrush");
            }
            else
            {
                HintText.Text = $"距今还有 {days} 天";
                HintText.Foreground = days <= 5
                    ? (Brush)FindResource("WarningBrush")
                    : (Brush)FindResource("SuccessBrush");
            }
        }
    }
}
