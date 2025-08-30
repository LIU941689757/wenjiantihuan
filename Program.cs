using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace wenjiantihuan
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // ===== 先做前置检查 =====
            // 检查当前程序目录下 work\PCSetup_Temp 是否存在指定文件（非 bin 文件夹）
            // 如果发现 NTADM000.exe / NTADM002.exe / NTCOM.dll 任意一个文件，则暂停处理
            if (PauseIfTargetsExist())
            {
                // 这里 return 表示直接终止后续逻辑
                // 如果希望即使发现文件也继续执行，可以把这行注释掉
                return;
            }

            // ===== 原有替换逻辑 =====
            // 定义源文件夹（要用来覆盖的文件所在）
            string text1 = @"C:\Users\qw941\OneDrive\桌面\test\filechange";
            // 定义目标文件夹（要被替换的文件所在）
            string text2 = @"C:\Users\qw941\OneDrive\桌面\test\work";

            // 获取源目录中的目标文件集合（字典形式）
            var files1 = GetTargetFiles(text1);
            // 获取目标目录中的目标文件集合
            var files2 = GetTargetFiles(text2);

            // 输出替换前的源文件信息
            Console.WriteLine("替换前：");
            foreach (var kv in files1)
                Console.WriteLine($"{kv.Key} -> {string.Join(", ", kv.Value)}");

            // 执行替换操作（用 text1 的文件覆盖 text2 的文件）
            ReplaceFiles(files1, files2);

            // 输出替换后的源文件信息
            Console.WriteLine("\n替换后：");
            foreach (var kv in files1)
                Console.WriteLine($"{kv.Key} -> {string.Join(", ", kv.Value)}");
        }

        /// <summary>
        /// 功能：
        /// 在 当前程序目录\work\PCSetup_Temp 下进行检查：
        /// - 忽略 bin 文件夹
        /// - 遍历其他子文件夹，递归查找目标文件
        /// - 如果发现 NTADM000.exe / NTADM002.exe / NTCOM.dll 中任意一个
        ///   -> 输出提示，显示文件名和所在目录
        ///   -> 等待用户按键
        ///   -> 返回 true 表示触发了暂停
        /// </summary>
        private static bool PauseIfTargetsExist()
        {
            // 获取程序所在目录，例如 bin\Debug\net48\
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;

            // 拼接出要检查的路径：当前目录\work\PCSetup_Temp
            string root = Path.Combine(baseDir, "work", "PCSetup_Temp");

            // 如果该路径不存在，就不需要检查，直接返回
            if (!Directory.Exists(root))
                return false;

            // 获取 PCSetup_Temp 下的一级子目录（不递归）
            // 并排除掉名字是 "bin" 的文件夹
            IEnumerable<string> subDirs = Directory.EnumerateDirectories(root, "*", SearchOption.TopDirectoryOnly)
                                                   .Where(d => !string.Equals(Path.GetFileName(d), "bin", StringComparison.OrdinalIgnoreCase));

            // 要查找的目标文件名数组（不区分大小写）
            string[] targets = { "NTADM000.exe", "NTADM002.exe", "NTCOM.dll" };

            // 遍历每个子文件夹
            foreach (var dir in subDirs)
            {
                // 遍历要找的文件名
                foreach (var target in targets)
                {
                    // 在该子目录内递归查找目标文件
                    var hit = Directory.EnumerateFiles(dir, target, SearchOption.AllDirectories).FirstOrDefault();

                    // 如果找到（hit 不为空）
                    if (!string.IsNullOrEmpty(hit))
                    {
                        // 输出提示：文件名 + 所在文件夹路径
                        Console.WriteLine($"暂停：发现 {Path.GetFileName(hit)} 于 {Path.GetDirectoryName(hit)}");

                        // 等待用户确认（按任意键继续）
                        Console.WriteLine("按任意键继续……（如需中止，请直接关闭窗口或在此处 return）");
                        Console.ReadKey(true);

                        // 返回 true 表示触发了“暂停条件”
                        return true;
                    }
                }
            }

            // 如果所有子目录都没有找到目标文件，则返回 false
            return false;
        }

        /// <summary>
        /// 获取指定文件夹下的目标文件集合。
        /// 返回值：
        ///   字典（Key = 文件名，Value = 文件路径列表）
        /// </summary>
        public static Dictionary<string, List<string>> GetTargetFiles(string folderPath)
        {
            // 预设要查找的文件名，初始值为空路径列表
            var result = new Dictionary<string, List<string>>
            {
                ["ntadm000.exe"] = new List<string>(),
                ["ntadm002.exe"] = new List<string>(),
                ["ntcom.dll"] = new List<string>()
            };

            // 如果文件夹不存在，直接返回空集合
            if (!Directory.Exists(folderPath))
                return result;

            // 获取该文件夹下的所有文件（包含子文件夹）
            var allFiles = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories);

            // 遍历所有文件
            foreach (var f in allFiles)
            {
                var name = Path.GetFileName(f).ToLower(); // 转小写比较
                if (result.ContainsKey(name))             // 如果是目标文件
                {
                    result[name].Add(f);                 // 加入对应列表
                }
            }

            return result;
        }

        /// <summary>
        /// 用源文件集合覆盖目标文件集合中的同名文件
        /// </summary>
        public static void ReplaceFiles(Dictionary<string, List<string>> sourceFiles,
                                        Dictionary<string, List<string>> targetFiles)
        {
            foreach (var key in sourceFiles.Keys)
            {
                // 如果源或目标没有文件，则跳过
                if (sourceFiles[key].Count == 0 || targetFiles[key].Count == 0)
                    continue;

                // 源集合的第一个文件作为“新版本文件”
                string srcFile = sourceFiles[key][0];

                // 遍历目标集合中的同名文件
                foreach (var dstFile in targetFiles[key])
                {
                    // 确保目标目录存在
                    var dir = Path.GetDirectoryName(dstFile);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);

                    // 复制并覆盖目标文件
                    File.Copy(srcFile, dstFile, true);

                    // 输出提示
                    Console.WriteLine($"已替换: {dstFile} <- {srcFile}");
                }
            }
        }
    }
}
