using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace Quantum.General
{
    /// <summary>
    /// Класс для работы с Open Babel, предоставляющий методы для конвертации файлов химических форматов.
    /// </summary>
    public class OpenBabel
    {
        /// <summary>
        /// Последнее сообщение об ошибке запуска/работы Open Babel.
        /// </summary>
        public static string LastError { get; private set; } = "";

        /// <summary>
        /// Ищет исполняемый файл в Path или по явно указанному пути.
        /// </summary>
        /// <param name="appPath">Путь к исполняемому файлу или имя в Path.</param>
        /// <returns>Полный путь, если файл найден; иначе null.</returns>
        public static string ResolveExecutable(string appPath)
        {
            if (string.IsNullOrWhiteSpace(appPath))
                appPath = "obabel.exe";

            if (Path.IsPathRooted(appPath) || appPath.IndexOfAny(new[] { '\\', '/' }) >= 0)
                return File.Exists(appPath) ? appPath : null;

            string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathVar.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    string candidate = Path.Combine(dir.Trim().Trim('"'), appPath);
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            try
            {
                if (File.Exists(appPath)) return Path.GetFullPath(appPath);
            }
            catch { }
            return null;
        }

        /// <summary>
        /// Проверяет доступность Open Babel.
        /// </summary>
        public static bool IsAvailable(string appPath = null)
        {
            return ResolveExecutable(appPath) != null;
        }

        /// <summary>
        /// Запускает внешнее приложение с указанными параметрами.
        /// </summary>
        /// <param name="appPath">Путь к исполняемому файлу приложения.</param>
        /// <param name="arguments">Аргументы командной строки для приложения.</param>
        /// <param name="workingDirectory">Рабочая директория для приложения.</param>
        /// <returns>Код завершения процесса. Возвращает -1 в случае ошибки.</returns>
        protected static int RunExternalApp(string appPath, string arguments = "", string workingDirectory = "")
        {
            LastError = "";
            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = appPath,
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using (var process = Process.Start(startInfo))
                {
                    // Асинхронное чтение обоих потоков исключает взаимную блокировку
                    // при большом объёме диагностического вывода Open Babel.
                    Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                    Task<string> errorTask = process.StandardError.ReadToEndAsync();
                    process.WaitForExit();
                    string output = outputTask.Result;
                    string error = errorTask.Result;
                    if (process.ExitCode != 0)
                    {
                        LastError = string.IsNullOrWhiteSpace(error) ? output : error;
                    }
                    return process.ExitCode;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                Console.WriteLine($"Ошибка: {ex.Message}");
                return -1;
            }
        }

        /// <summary>
        /// Конвертирует файл из одного формата в другой с использованием Open Babel.
        /// </summary>
        /// <param name="inputFile">Путь к входному файлу.</param>
        /// <param name="outputFile">Путь к выходному файлу.</param>
        /// <param name="Format">Формат выходного файла.</param>
        /// <param name="Gen3D">Генерировать ли 3D-структуру средствами молекулярной механики.</param>
        /// <param name="appPath">Путь к obabel.exe (по умолчанию — из Path).</param>
        /// <returns>Код завершения процесса. Возвращает -1 в случае ошибки.</returns>
        public static int Convert(string inputFile, string outputFile, string Format, bool Gen3D = false, string appPath = null)
        {
            string openBabelPath = ResolveExecutable(appPath) ?? (string.IsNullOrWhiteSpace(appPath) ? "obabel.exe" : appPath);
            string arguments = $"\"{inputFile}\" -o {Format} -O \"{outputFile}\"";
            if (Gen3D) arguments += " --gen3d best -h";
            return RunExternalApp(openBabelPath, arguments);
        }

        /// <summary>
        /// Конвертирует файл в формат XYZ с генерацией 3D-структуры (молекулярная механика Open Babel).
        /// </summary>
        public static int ConvertToXYZ3D(string inputFile, string outputFile, string appPath = null)
        {
            return Convert(inputFile, outputFile, "xyz", true, appPath);
        }

        /// <summary>
        /// Конвертирует файл в формат PDBQT с использованием Open Babel.
        /// </summary>
        /// <param name="inputFile">Путь к входному файлу.</param>
        /// <param name="outputFile">Путь к выходному файлу.</param>
        /// <param name="appPath">Путь к obabel.exe (по умолчанию — из Path).</param>
        /// <returns>Код завершения процесса. Возвращает -1 в случае ошибки.</returns>
        public static int ConvertToPDBQT(string inputFile, string outputFile, string appPath = null)
        {
            return Convert(inputFile, outputFile, "pdbqt", true, appPath);
        }
    }
}
