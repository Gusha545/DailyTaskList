using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using TaskList.Models;
using TaskList.Services;

namespace TaskList
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<TaskItem> ActiveTasks { get; } = new();

        public ObservableCollection<TaskItem> CompletedTasks { get; } = new();

        public ICollectionView ActiveTasksView { get; }

        public ICollectionView CompletedTasksView { get; }

        private readonly DispatcherTimer _countdownTimer;

        public MainWindow()
        {
            InitializeComponent();

            ActiveTasksView = CollectionViewSource.GetDefaultView(ActiveTasks);
            ActiveTasksView.SortDescriptions.Add(
                new SortDescription(nameof(TaskItem.Deadline), ListSortDirection.Ascending));

            CompletedTasksView = CollectionViewSource.GetDefaultView(CompletedTasks);
            CompletedTasksView.SortDescriptions.Add(
                new SortDescription(nameof(TaskItem.CompletedAt), ListSortDirection.Descending));

            DataContext = this;

            LoadTasks();

            DeadlinePicker.SelectedDate = DateTime.Today;
            UpdateTodayText();
            UpdatePreview();

            _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            _countdownTimer.Tick += (_, _) =>
            {
                UpdateTodayText();
                foreach (var task in ActiveTasks) task.RefreshCountdown();
            };

            Loaded += MainWindow_Loaded;
        }

        private void LoadTasks()
        {
            foreach (var task in TaskStorage.LoadTasks())
            {
                if (task.CompletedAt.HasValue)
                    CompletedTasks.Add(task);
                else
                    ActiveTasks.Add(task);
            }
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _countdownTimer.Start();

            // 等界面完成首次渲染后再弹提醒，避免主窗口空白
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(ShowDeadlineReminder));
        }

        /// <summary>启动时提醒 5 天及以内到期（含逾期）的待办任务。</summary>
        private void ShowDeadlineReminder()
        {
            var urgentTasks = ActiveTasks
                .Where(task => task.IsUrgent)
                .OrderBy(task => task.Deadline)
                .ToList();

            if (urgentTasks.Count == 0) return;

            var lines = urgentTasks.Select(task =>
                $"• {task.Name}（{task.RemainingText}，截止 {task.DeadlineText}）");

            var message = $"以下 {urgentTasks.Count} 个任务将在 5 天内到期或已逾期，请及时处理：\n\n"
                          + string.Join("\n", lines);

            MessageBox.Show(this, message, "任务到期提醒", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            var name = TaskNameBox.Text.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show(this, "请输入任务名称。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                TaskNameBox.Focus();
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

            ActiveTasks.Add(new TaskItem { Name = name, Deadline = deadline });
            SaveAll();

            TaskNameBox.Clear();
            DeadlinePicker.SelectedDate = DateTime.Today;
            UpdatePreview();
            TaskNameBox.Focus();
        }

        private void CompleteTask_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not TaskItem task) return;

            task.CompletedAt = DateTime.Now;
            ActiveTasks.Remove(task);
            CompletedTasks.Add(task);

            SaveAll();
            TaskStorage.AppendCompletedRecord(task);
        }

        private void EditTask_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not TaskItem task) return;

            var dialog = new EditTaskWindow(task) { Owner = this };
            if (dialog.ShowDialog() != true) return;

            task.Name = dialog.TaskName;
            task.Deadline = dialog.TaskDeadline;

            ActiveTasksView.Refresh();
            SaveAll();
        }

        private void DeleteTask_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is not TaskItem task) return;

            var result = MessageBox.Show(this, $"确定要删除任务「{task.Name}」吗？", "删除任务",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            ActiveTasks.Remove(task);
            SaveAll();
        }

        private void ExportCompleted_Click(object sender, RoutedEventArgs e)
        {
            if (CompletedTasks.Count == 0)
            {
                MessageBox.Show(this, "暂无已完成任务可以导出。", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "导出已完成任务",
                Filter = "CSV 文件 (*.csv)|*.csv",
                FileName = $"已完成任务_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (dialog.ShowDialog(this) != true) return;

            try
            {
                var ordered = CompletedTasks.OrderByDescending(task => task.CompletedAt);
                TaskStorage.ExportCompleted(ordered, dialog.FileName);
                MessageBox.Show(this, $"导出成功：\n{dialog.FileName}", "导出完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"导出失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DeadlinePicker_SelectedDateChanged(object sender, SelectionChangedEventArgs e) => UpdatePreview();

        private void TaskNameBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) AddTask_Click(sender, e);
        }

        private void UpdatePreview()
        {
            if (PreviewText is null) return;

            if (DeadlinePicker.SelectedDate is not DateTime deadline)
            {
                PreviewText.Text = "请选择日期";
                PreviewText.Foreground = (Brush)FindResource("MutedBrush");
                return;
            }

            var days = (deadline.Date - DateTime.Today).Days;
            if (days < 0)
            {
                PreviewText.Text = "日期已过";
                PreviewText.Foreground = (Brush)FindResource("DangerBrush");
            }
            else if (days == 0)
            {
                PreviewText.Text = "今天到期";
                PreviewText.Foreground = (Brush)FindResource("WarningBrush");
            }
            else
            {
                PreviewText.Text = $"剩余 {days} 天";
                PreviewText.Foreground = days <= 5
                    ? (Brush)FindResource("WarningBrush")
                    : (Brush)FindResource("SuccessBrush");
            }
        }

        private void UpdateTodayText()
        {
            TodayText.Text = DateTime.Now.ToString("yyyy年MM月dd日 dddd");
        }

        private void SaveAll()
        {
            TaskStorage.SaveTasks(ActiveTasks.Concat(CompletedTasks));
        }
    }
}
