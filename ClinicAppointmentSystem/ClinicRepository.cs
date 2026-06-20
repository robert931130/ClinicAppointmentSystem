using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ClinicAppointmentSystem
{
    public sealed class ClinicRepository
    {
        private string dataDirectory;
        private string doctorsPath;
        private string appointmentsPath;

        public ClinicRepository()
        {
            dataDirectory = GetDefaultDataDirectory();
            UpdatePaths();
            EnsureDataFiles();
        }

        private void UpdatePaths()
        {
            doctorsPath = Path.Combine(dataDirectory, "doctors.csv");
            appointmentsPath = Path.Combine(dataDirectory, "appointments.txt");
        }

        private static string GetDefaultDataDirectory()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            while (!string.IsNullOrEmpty(dir))
            {
                if (Directory.GetFiles(dir, "*.csproj").Length > 0)
                {
                    string projectDataDir = Path.Combine(dir, "Data");
                    return projectDataDir;
                }
                dir = Path.GetDirectoryName(dir);
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Data");
        }

        public string DataDirectory
        {
            get { return dataDirectory; }
        }

        public void ChangeDataDirectory(string newDir)
        {
            if (string.IsNullOrWhiteSpace(newDir) || !Directory.Exists(newDir))
            {
                throw new ArgumentException("無效的資料夾路徑。");
            }
            dataDirectory = newDir;
            UpdatePaths();
            EnsureDataFiles();
        }

        public string DoctorsPath
        {
            get { return doctorsPath; }
        }

        public string AppointmentsPath
        {
            get { return appointmentsPath; }
        }

        public List<Doctor> LoadDoctors()
        {
            return File.ReadAllLines(doctorsPath, Encoding.UTF8)
                .Skip(1)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(ParseDoctor)
                .ToList();
        }

        public List<Appointment> LoadAppointments()
        {
            if (!File.Exists(appointmentsPath))
            {
                return new List<Appointment>();
            }

            return File.ReadAllLines(appointmentsPath, Encoding.UTF8)
                .Skip(1)
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Select(ParseAppointment)
                .Where(item => item != null)
                .OrderBy(item => item.Date)
                .ThenBy(item => item.DoctorId)
                .ThenBy(item => item.Number)
                .ToList();
        }

        public List<Appointment> GetDoctorAppointments(DateTime date, string doctorId)
        {
            return LoadAppointments()
                .Where(item => item.Date.Date == date.Date && item.DoctorId == doctorId)
                .OrderBy(item => item.Number)
                .ToList();
        }

        public Appointment AddAppointment(DateTime date, string doctorId, string patientName)
        {
            List<Appointment> appointments = LoadAppointments();
            bool duplicated = appointments.Any(item =>
                item.Date.Date == date.Date &&
                item.DoctorId == doctorId &&
                string.Equals(item.PatientName.Trim(), patientName.Trim(), StringComparison.CurrentCultureIgnoreCase));

            if (duplicated)
            {
                throw new InvalidOperationException("同一天、同一位醫生不可重複掛同一位病患。");
            }

            int nextNumber = appointments
                .Where(item => item.Date.Date == date.Date && item.DoctorId == doctorId)
                .Select(item => item.Number)
                .DefaultIfEmpty(0)
                .Max() + 1;

            Appointment appointment = new Appointment
            {
                Date = date.Date,
                DoctorId = doctorId,
                Number = nextNumber,
                PatientName = patientName.Trim(),
                Status = "未診"
            };

            appointments.Add(appointment);
            SaveAppointments(appointments);
            return appointment;
        }

        public void SaveDoctorAppointments(DateTime date, string doctorId, IEnumerable<Appointment> currentAppointments)
        {
            List<Appointment> appointments = LoadAppointments();
            appointments.RemoveAll(item => item.Date.Date == date.Date && item.DoctorId == doctorId);
            appointments.AddRange(currentAppointments.Select(item => new Appointment
            {
                Date = date.Date,
                DoctorId = doctorId,
                Number = item.Number,
                PatientName = item.PatientName,
                Status = item.Status
            }));
            SaveAppointments(appointments);
        }

        public void UpdateStatus(DateTime date, string doctorId, int number, string status)
        {
            List<Appointment> appointments = LoadAppointments();
            Appointment target = appointments.FirstOrDefault(item =>
                item.Date.Date == date.Date &&
                item.DoctorId == doctorId &&
                item.Number == number);

            if (target == null)
            {
                throw new InvalidOperationException("找不到指定的掛號紀錄。");
            }

            target.Status = status;
            SaveAppointments(appointments);
        }

        public void CancelAppointment(DateTime date, string doctorId, int number)
        {
            List<Appointment> appointments = LoadAppointments();
            int removed = appointments.RemoveAll(item =>
                item.Date.Date == date.Date &&
                item.DoctorId == doctorId &&
                item.Number == number);

            if (removed == 0)
            {
                throw new InvalidOperationException("找不到指定的掛號紀錄。");
            }

            SaveAppointments(appointments);
        }

        private void SaveAppointments(IEnumerable<Appointment> appointments)
        {
            List<string> lines = new List<string>
            {
                "日期,醫生編號,掛號號碼,病患姓名,看診狀態"
            };

            lines.AddRange(appointments
                .OrderBy(item => item.Date)
                .ThenBy(item => item.DoctorId)
                .ThenBy(item => item.Number)
                .Select(item => string.Join(",",
                    item.Date.ToString("yyyy-MM-dd"),
                    Escape(item.DoctorId),
                    item.Number.ToString(CultureInfo.InvariantCulture),
                    Escape(item.PatientName),
                    Escape(item.Status))));

            File.WriteAllLines(appointmentsPath, lines, Encoding.UTF8);
        }

        public void SaveDoctors(IEnumerable<Doctor> doctorsList)
        {
            List<string> lines = new List<string>
            {
                "醫生編號,醫生姓名,科別,看診星期與午別,看診地點"
            };

            lines.AddRange(doctorsList
                .Select(item => string.Join(",",
                    Escape(item.Id),
                    Escape(item.Name),
                    Escape(item.Department),
                    Escape(item.ClinicTime),
                    Escape(item.Location))));

            File.WriteAllLines(doctorsPath, lines, Encoding.UTF8);
        }

        public void DeleteDoctorAndAppointments(string doctorId)
        {
            List<Doctor> doctors = LoadDoctors();
            doctors.RemoveAll(d => d.Id == doctorId);
            SaveDoctors(doctors);

            List<Appointment> appointments = LoadAppointments();
            appointments.RemoveAll(a => a.DoctorId == doctorId);
            SaveAppointments(appointments);
        }

        private void EnsureDataFiles()
        {
            if (!Directory.Exists(dataDirectory))
            {
                Directory.CreateDirectory(dataDirectory);
            }

            if (File.Exists(doctorsPath))
            {
                string firstLine = File.ReadLines(doctorsPath).FirstOrDefault();
                if (firstLine != null && !firstLine.Contains("看診地點"))
                {
                    try
                    {
                        File.Delete(doctorsPath);
                        if (File.Exists(appointmentsPath))
                        {
                            File.Delete(appointmentsPath);
                        }
                    }
                    catch { }
                }
            }

            if (!File.Exists(doctorsPath))
            {
                File.WriteAllLines(doctorsPath, new[]
                {
                    "醫生編號,醫生姓名,科別,看診星期與午別,看診地點",
                    "D001,王志明,家醫科,週一上午,第一診間",
                    "D002,林雅婷,小兒科,週三下午,第二診間",
                    "D003,陳建宏,骨科,週五上午,第三診間",
                    "D004,黃美玲,皮膚科,週二晚上,第一診間",
                    "D005,張育誠,耳鼻喉科,週四下午,第二診間",
                    "D006,陳小華,家醫科,週一上午,第二診間",
                    "D007,李明樹,家醫科,週三下午,第一診間",
                    "D008,徐美芳,小兒科,週三下午,第三診間",
                    "D009,趙國榮,骨科,週五下午,第三診間",
                    "D010,林志強,皮膚科,週二晚上,第二診間",
                    "D011,吳欣怡,耳鼻喉科,週四下午,第一診間"
                }, Encoding.UTF8);
            }

            if (!File.Exists(appointmentsPath))
            {
                DateTime today = DateTime.Today;
                File.WriteAllLines(appointmentsPath, new[]
                {
                    "日期,醫生編號,掛號號碼,病患姓名,看診狀態",
                    string.Format("{0},D001,1,李小華,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D001,2,陳怡君,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D001,3,劉冠宇,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D001,4,林志明,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D001,5,王大同,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D002,1,吳佳蓉,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D002,2,張美麗,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D002,3,李國華,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D003,1,趙敏,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D003,2,張無忌,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D005,1,陳美玲,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D005,2,林雅雯,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D005,3,周杰倫,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D005,4,蔡依林,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D011,1,曾國城,已診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D011,2,徐乃麟,未診", today.ToString("yyyy-MM-dd")),
                    string.Format("{0},D011,3,康康,未診", today.ToString("yyyy-MM-dd"))
                }, Encoding.UTF8);
            }
        }

        private static Doctor ParseDoctor(string line)
        {
            string[] fields = SplitCsv(line);
            if (fields.Length < 4)
            {
                throw new FormatException("doctors.csv 欄位不足：" + line);
            }

            return new Doctor
            {
                Id = fields[0],
                Name = fields[1],
                Department = fields[2],
                ClinicTime = fields[3],
                Location = fields.Length > 4 ? fields[4] : "未指定"
            };
        }

        private static Appointment ParseAppointment(string line)
        {
            string[] fields = SplitCsv(line);
            if (fields.Length < 5)
            {
                return null;
            }

            DateTime date;
            int number;
            if (!DateTime.TryParseExact(fields[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) ||
                !int.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out number))
            {
                return null;
            }

            return new Appointment
            {
                Date = date,
                DoctorId = fields[1],
                Number = number,
                PatientName = fields[3],
                Status = fields[4]
            };
        }

        private static string[] SplitCsv(string line)
        {
            List<string> result = new List<string>();
            StringBuilder field = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char current = line[i];
                if (current == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (current == ',' && !inQuotes)
                {
                    result.Add(field.ToString());
                    field.Clear();
                }
                else
                {
                    field.Append(current);
                }
            }

            result.Add(field.ToString());
            return result.ToArray();
        }

        private static string Escape(string value)
        {
            value = value ?? string.Empty;
            if (value.Contains(",") || value.Contains("\"") || value.Contains("\r") || value.Contains("\n"))
            {
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            }

            return value;
        }
    }
}
