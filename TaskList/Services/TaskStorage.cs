using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using TaskList.Models;

namespace TaskList.Services
{
    /// <summary>
    /// 负责任务的本地读写，数据保存在 %AppData%\TaskList。
    /// </summary>
    public static class TaskStorage
    {
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        public static string DataFolder { get; } =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskList");

        private static string TasksFile => Path.Combine(DataFolder, "tasks.json");
        private static string CompletedCsvFile => Path.Combine(DataFolder, "completed_tasks.csv");

        public static List<TaskItem> LoadTasks()
        {
            try
            {
                if (!File.Exists(TasksFile)) return new List<TaskItem>();
                var json = File.ReadAllText(TasksFile);
                return JsonSerializer.Deserialize<List<TaskItem>>(json, JsonOptions) ?? new List<TaskItem>();
            }
            catch
            {
                // 文件损坏时不影响程序启动
                return new List<TaskItem>();
            }
        }

        public static void SaveTasks(IEnumerable<TaskItem> tasks)
        {
            try
            {
                Directory.CreateDirectory(DataFolder);
                File.WriteAllText(TasksFile, JsonSerializer.Serialize(tasks.ToList(), JsonOptions));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"保存任务失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>完成任务时自动追加一条记录到本地 CSV。</summary>
        public static void AppendCompletedRecord(TaskItem task)
        {
            try
            {
                Directory.CreateDirectory(DataFolder);
                var isNew = !File.Exists(CompletedCsvFile);
                var sb = new StringBuilder();
                if (isNew) sb.AppendLine("任务名称,截止日期,完成时间");
                sb.AppendLine($"{Escape(task.Name)},{task.DeadlineText},{task.CompletedAtText}");
                File.AppendAllText(CompletedCsvFile, sb.ToString(), new UTF8Encoding(true));
            }
            catch
            {
                // 记录失败不阻断主流程
            }
        }

        /// <summary>把已完成任务导出为 CSV 文件。</summary>
        public static void ExportCompleted(IEnumerable<TaskItem> tasks, string path)
        {
            var sb = new StringBuilder();
            sb.AppendLine("任务名称,截止日期,完成时间");
            foreach (var task in tasks)
            {
                sb.AppendLine($"{Escape(task.Name)},{task.DeadlineText},{task.CompletedAtText}");
            }

            var folder = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }

        private static string Escape(string value)
        {
            if (!value.Contains(',') && !value.Contains('"') && !value.Contains('\n') && !value.Contains('\r'))
                return value;
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }
    }
}
