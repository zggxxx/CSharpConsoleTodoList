using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using static Step1_Calendar.Program;

namespace Step1_Calendar
{
	internal class Program
	{
		/// <summary>
		/// 全局配置类
		/// </summary>
		private static ConfigInfo _configInfo;
		/// <summary>
		/// 配置文件
		/// </summary>
		private static string _file = Environment.CurrentDirectory + "\\config.json";
		//消息
		private const string MSG_WELCOME = "欢迎！\"{0}\"";
		private const string MSG_INIT = "第一次使用，正在初始化...";
		private const string MSG_INIT_F = "初始化成功！";
		private const string MSG_INIT_NAME = "请输入用户名（支持中文和英文字母）：";
		private const string MSG_ERROR = "发生错误：{0}";
		private const string MSG_ERROR_JSON = "config.json文件损坏";
		private const string MSG_WARN_NAME = "名字\"{0}\"不合规。";
		private const string MSG_ERROR_INPUT = "错误的命令格式。";
		private const string MSG_EXIT = "退出程序！";
		private const string MSG_HELP = "说明：list（代办事项列表）init（初始化）、add（添加代办事项）、del（删除代办事项）、edit（编辑待办事项）、query（查询代办事项）。";
		private const string MSG_STARTTIME_IN = "请输入开始时间：";
		private const string MSG_WARN_STARTTIME = "请输入正确的时间格式（只能设置未来时间为开始时间）";
		private const string MSG_ENDTIME_IN = "请输入结束时间：";
		private const string MSG_WARN_ENDTIME = "请输入正确的时间格式（结束时间必须大于开始时间）";
		private const string MSG_WARN_BADTIME = "时间格式错误";
		private const string MSG_WARN_INPUT_LACK = "添加待办事项，至少需要输入标题、优先级、内容";
		private const string MSG_WARN_LIST = "查询到\"0\"条记录";
		private const string MSG_TITLE_IN = "请输入标题：";
		private const string MSG_WARN_TITLE = "输入了错误的标题";
		private const string MSG_LEVEL_IN = "请选择等级，Low、Middle、High：";
		private const string MSG_WARN_LEVEL = "请输入Low、Middle、High。";
		private const string MSG_WARN_QUERY_LACK = "缺少查询参数\"-id\"。";
		private const string MSG_WARN_DELETE_LACK = "缺少删除参数\"-id\"。";
		private const string MSG_WARN_EDIT_LACK = "请输入要编辑的计划ID。";
		private const string MSG_WARN_DELETE = "目标ID不存在。";
		private const string MSG_WARN_QUERY = "未查询到该条计划。";
		private const string MSG_WARN_EDIT = "目标ID不存在。";
		private const string MSG_WARN_ID = "不是有效ID";
		private const string MSG_WARN_INIT = "初始化命令不支持任何参数。";
		private const string MSG_ERROR_INIT = "重置失败。";
		private const string MSG_DETAILS_IN = "请输入具体内容：";
		private const string MSG_WARN_DETAILS = "输入了错误的内容";

		private const string MSG_ADD_SUCCESS = "添加成功！";
		private const string MSG_DELETE_SUCCESS = "删除成功！";
		private const string MSG_EDIT_SUCCESS = "修改成功";
		private const string MSG_EDIT_INFO = "计划详情如下：";
		private const string MSG_WELCOME_TODAY = "今日代办：";
		private const string MSG_INFO_RESTART = "开始重置...";
		private const string MSG_LINE_SP = "==========";
		private const string MSG_TEST = "这是一条测试信息";

		////命令参数
		//private static readonly Dictionary<string, Type> _listParams = new Dictionary<string, Type> {
		//	{P_ST,typeof(DateTime) },
		//	{P_ET,typeof(DateTime) },
		//	{P_ID,typeof(uint) },
		//	{P_OFFSET,typeof(uint) }
		//};
		//private static readonly Dictionary<string, Type> _addParams = new Dictionary<string, Type>
		//{
		//	{P_TITLE,typeof(string) },
		//	{P_ST,typeof(DateTime) },
		//	{P_ET,typeof(DateTime) },
		//	{P_LV, typeof(uint) },
		//	{P_DETAILS,typeof(string) }
		//};
		//private static readonly Dictionary<string, Type> _delParams = new Dictionary<string, Type>
		//{
		//	{P_ID,typeof(uint) }
		//};
		//private static readonly Dictionary<string, Type> _editParams = new Dictionary<string, Type>
		//{
		//	{P_ID,typeof(uint) }
		//};
		//正则字符串
		private const string REG_USERNAME = @"^[A-Za-z\u4E00-\u9FFF]+$";
		/// <summary>
		/// 运行标识
		/// </summary>
		private static bool _running = true;

		private const long _defaultDuration = 24 * 60 * 60 * 1000L;
		static void Main(string[] args)
		{
			try
			{
				try
				{
					Init();
				}
				catch (JsonException)
				{
					PrintError(MSG_ERROR_JSON);
					PrintInfo(MSG_INFO_RESTART);
					File.Copy(_file,_file + ".bak",true);
					File.Delete(_file);
					Init();
				}
				PrintInfo(string.Format(MSG_WELCOME, _configInfo.UserName));
				PrintInfo(string.Format(MSG_HELP));
				WelcomeCalendar();
				while (_running)
				{
					try
					{
						UserInput userInput = CommandParser.Parse(Console.ReadLine());
						switch (userInput.CommandType)
						{
							case CommandTypeEnum.List:
								ListCalendar(userInput);
								break;
							case CommandTypeEnum.Init:
								InitByNew(userInput);
								break;
							case CommandTypeEnum.Add:
								AddCalendar(userInput);
								break;
							case CommandTypeEnum.Delete:
								DeleteCalendar(userInput);
								break;
							case CommandTypeEnum.Edit:
								EditCalendar(userInput);
								break;
							case CommandTypeEnum.Query:
								QueryCalendar(userInput);
								break;
							case CommandTypeEnum.Test:
								Test(userInput);
								break;
							case CommandTypeEnum.None:
							default:
								throw new Exception(MSG_ERROR_INPUT);
						}
					}
					catch (ExitCommandException)
					{
						Environment.ExitCode = 0;
						PrintWarning(MSG_EXIT);
						return;
					}
					catch (Exception ex)
					{
						PrintError(ex.Message);
					}
				}
			}
			catch (Exception ex)
			{
				Environment.ExitCode = 1;
				PrintError(ex.Message);
			}
		}
		private static DateTime ReadDateTime(string prompt,string warnMsg,Func<DateTime,bool> validate)
		{
			while (true)
			{
				PrintCMD(prompt);
				string startTimeStr = ReadParamInput();
				if (DateTime.TryParse(startTimeStr, out var startTime) && validate(startTime))
				{
					return startTime;
				}
				PrintWarning(warnMsg);
			}
		}
		private static TaskLevelEnum ReadTaskLevel(string prompt,string warnMsg)
		{
			while (true)
			{
				PrintCMD(prompt);
				string taskLevelStr = ReadParamInput();
				if(Enum.TryParse(taskLevelStr,out TaskLevelEnum taskLevel) && 
					Enum.IsDefined(typeof(TaskLevelEnum),taskLevel))
				{
					return taskLevel;
				}
				PrintWarning(warnMsg);
			}
		}
		private static string ReadDetails(string prompt,string warnMsg)
		{
			while (true)
			{
				PrintCMD(prompt);
				string detailsStr = ReadParamInput();
				if(detailsStr != null && detailsStr.Length > 0)
				{
					return detailsStr;
				}
				PrintWarning(warnMsg);
			}
		}
		private static string ReadTitle(string prompt,string warnMsg)
		{
			while (true)
			{
				PrintCMD(prompt);
				string titleStr = ReadParamInput();
				if(titleStr != null && titleStr.Length > 0)
				{
					return titleStr;
				}
				PrintWarning(warnMsg);
			}
		}
		private static void WelcomeCalendar()
		{
			var calendarInfos = _configInfo.CalendarInfos.Where(x => x.StartTime < DateTime.Today.AddDays(1) && x.EndTime >= DateTime.Today).OrderBy(x => x.StartTime).Take(20).ToList();
			if (calendarInfos.Count > 0)
			{
				PrintWarning(MSG_WELCOME_TODAY);
			}
			foreach (var calendarInfo in calendarInfos)
			{
				PrintData(MSG_LINE_SP);
				PrintData(calendarInfo.ToString());
			}
		}
		private static void AddCalendar(UserInput userInput)
		{
			Dictionary<string,object> args = new Dictionary<string,object>();
			if (userInput.Args == null || userInput.Args.Length == 0)
			{
				DateTime startTime = ReadDateTime(MSG_STARTTIME_IN,MSG_WARN_STARTTIME,v=>v>DateTime.Now);
				DateTime endTime = ReadDateTime(MSG_ENDTIME_IN, MSG_WARN_ENDTIME, v => v > startTime);
				TaskLevelEnum taskLevel = ReadTaskLevel(MSG_LEVEL_IN,MSG_WARN_LEVEL);
				string details = ReadDetails(MSG_DETAILS_IN,MSG_WARN_DETAILS);
				string title = ReadTitle(MSG_TITLE_IN,MSG_WARN_TITLE);
				args.Add(CommandParser.P_ST,startTime);
				args.Add(CommandParser.P_ET,endTime);
				args.Add(CommandParser.P_TITLE,title);
				args.Add(CommandParser.P_DETAILS,details);
				args.Add(CommandParser.P_LV, taskLevel);
			}
			else
			{
				for (int i=0; i<userInput.Args.Length - 1;i++)
				{
					string argName = userInput.Args[i];
					string argValue = userInput.Args[i+1];
					if (argName == CommandParser.P_ST || argName == CommandParser.P_ET)
					{
						if(DateTime.TryParse(argValue, out var dateTime))
						{
							args.Add(argName, dateTime);
							i++;
						}
						else
						{
							throw new Exception(MSG_WARN_BADTIME);
						}
					}
					else if (argName == CommandParser.P_LV)
					{
						if (Enum.TryParse(argValue,out TaskLevelEnum taskLevel) && Enum.IsDefined(typeof(TaskLevelEnum),taskLevel) 
							&& !int.TryParse(argValue,out int lv))
						{
							args.Add(argName, taskLevel);
							i++;
						}
						else
						{
							throw new Exception(MSG_WARN_LEVEL);
						}
					}
					else if(argName == CommandParser.P_DETAILS || argName == CommandParser.P_TITLE)
					{
						args.Add(argName, argValue);
						i++;
					}

				}

				if (args.Where(x => x.Key == CommandParser.P_TITLE || x.Key == CommandParser.P_LV || x.Key == CommandParser.P_DETAILS).Count() != 3)
				{
					throw new Exception(MSG_WARN_INPUT_LACK);
				}
				if (args[CommandParser.P_TITLE] == null || args[CommandParser.P_LV] == null || args[CommandParser.P_DETAILS] == null)
				{
					throw new Exception(MSG_WARN_INPUT_LACK);
				}
				if (!args.Any(x => x.Key == CommandParser.P_ST))
				{
					args.Add(CommandParser.P_ST, DateTime.Now + TimeSpan.FromMinutes(30));
				}
				if (!args.Any(x => x.Key == CommandParser.P_ET))
				{
					args.Add(CommandParser.P_ET, (DateTime)args[CommandParser.P_ST] + TimeSpan.FromMilliseconds(_defaultDuration));
				}

				if ((DateTime)args[CommandParser.P_ST] <= DateTime.Now)
				{
					throw new Exception(MSG_WARN_STARTTIME);
				}
				if ((DateTime)args[CommandParser.P_ST] >= (DateTime)args[CommandParser.P_ET])
				{
					throw new Exception(MSG_WARN_ENDTIME);
				}
			}
			CalendarInfo calendarInfo = new CalendarInfo();
			calendarInfo.StartTime = (DateTime)args[CommandParser.P_ST];
			calendarInfo.EndTime = (DateTime)args[CommandParser.P_ET];
			calendarInfo.Title = (string)args[CommandParser.P_TITLE];
			calendarInfo.TaskLevel = (TaskLevelEnum)args[CommandParser.P_LV];
			calendarInfo.Details = (string)args[CommandParser.P_DETAILS];

			calendarInfo.ID =_configInfo.CalendarInfos.Count == 0 ? 1 :  _configInfo.CalendarInfos.Max(x => x.ID) + 1;
			_configInfo.CalendarInfos.Add(calendarInfo);
			PrintData(calendarInfo.ToString());
			Save();
			PrintData(MSG_ADD_SUCCESS);
		}
		private static void ListCalendar(UserInput userInput)
		{
			List<CalendarInfo> calendarInfos = new List<CalendarInfo>();
			if(userInput.Args == null || userInput.Args.Length == 0)
			{
				calendarInfos = ListCalendarByDefault();
			}
			else
			{
				calendarInfos = ListCalendarByInput(userInput);
			}
			if (calendarInfos == null || calendarInfos.Count == 0)
			{
				PrintWarning(MSG_WARN_LIST);
			}
			else 
			{
				foreach (var c in calendarInfos)
				{
					PrintData(MSG_LINE_SP);
					PrintData(c.ToString());
				}
			}
		}
		private static void QueryCalendar(UserInput userInput)
		{
			if (userInput.Args != null && userInput.Args.Length > 0)
			{
				if (!userInput.Args.Contains(CommandParser.P_ID))
				{
					throw new Exception(MSG_WARN_QUERY_LACK);
				}
				else
				{
					int index = Array.IndexOf(userInput.Args, CommandParser.P_ID) + 1;
					if (index < userInput.Args.Length)
					{
						if (uint.TryParse(userInput.Args[index],out var id))
						{
							CalendarInfo calendar = QueryCalendarById(id);
							if (calendar != null)
							{
								PrintData(calendar.ToString());
							}
							else
							{
								PrintWarning(MSG_WARN_QUERY);
							}
						}
						else
						{
							throw new Exception(MSG_WARN_ID);
						}
					}
					else
					{
						throw new Exception(MSG_WARN_ID);
					}
				}
			}
			else
			{
				throw new Exception(MSG_WARN_QUERY_LACK);
			}
		}
		private static void DeleteCalendar(UserInput userInput)
		{
			if (userInput.Args != null && userInput.Args.Length >0)
			{
				if (!userInput.Args.Contains(CommandParser.P_ID))
				{
					throw new Exception(MSG_WARN_DELETE_LACK);
				}
				else
				{
					int index = Array.IndexOf(userInput.Args, CommandParser.P_ID) + 1;
					if (index < userInput.Args.Length)
					{
						if (uint.TryParse(userInput.Args[index], out var id))
						{
							CalendarInfo calendar = QueryCalendarById(id);
							if (calendar != null)
							{
								_configInfo.CalendarInfos.Remove(calendar);
								Save();
								PrintData(MSG_DELETE_SUCCESS);
							}
							else
							{
								PrintWarning(MSG_WARN_DELETE);
							}
						}
						else
						{
							throw new Exception(MSG_WARN_ID);
						}
					}
					else
					{
						throw new Exception(MSG_WARN_ID);
					}
				}
			}
			else
			{
				throw new Exception(MSG_WARN_DELETE_LACK);
			}
		}
		private static void EditCalendar(UserInput userInput)
		{
			if (userInput.Args != null && userInput.Args.Length > 0)
			{
				if (!userInput.Args.Contains(CommandParser.P_ID))
				{
					throw new Exception(MSG_WARN_EDIT_LACK);
				}
				else
				{
					int index = Array.IndexOf(userInput.Args, CommandParser.P_ID) + 1;
					if (index < userInput.Args.Length)
					{
						if (uint.TryParse(userInput.Args[index], out var id))
						{
							CalendarInfo calendar = QueryCalendarById(id);
							if (calendar != null)
							{
								EditCalendar(calendar);
								Save();
								PrintData(MSG_EDIT_SUCCESS);
							}
							else
							{
								PrintWarning(MSG_WARN_EDIT);
							}
						}
						else
						{
							throw new Exception(MSG_WARN_ID);
						}
					}
					else
					{
						throw new Exception(MSG_WARN_ID);
					}
				}
			}
			else
			{
				throw new Exception(MSG_WARN_EDIT_LACK);
			}
		}
		private static void EditCalendar(CalendarInfo calendarInfo)
		{
			PrintInfo(MSG_EDIT_INFO);
			PrintData(MSG_LINE_SP);
			PrintData(calendarInfo.ToString());
			PrintData(MSG_LINE_SP);
			string title = ReadTitle(MSG_TITLE_IN, MSG_WARN_TITLE);
			DateTime startTime = ReadDateTime(MSG_STARTTIME_IN, MSG_WARN_STARTTIME, v => v > DateTime.Now);
			DateTime endTime = ReadDateTime(MSG_ENDTIME_IN, MSG_WARN_ENDTIME, v => v > startTime);
			TaskLevelEnum taskLevel = ReadTaskLevel(MSG_LEVEL_IN, MSG_WARN_LEVEL);
			string details = ReadDetails(MSG_DETAILS_IN, MSG_WARN_DETAILS);
			calendarInfo.Title = title;
			calendarInfo.StartTime = startTime;
			calendarInfo.EndTime = endTime;
			calendarInfo.TaskLevel = taskLevel;
			calendarInfo.Details = details;
		}
		private static List<CalendarInfo> ListCalendarByDefault()
		{
			return _configInfo.CalendarInfos.Where(x => x.StartTime >= DateTime.Today).OrderBy(x => x.StartTime).Take(20).ToList();
		}
		private static List<CalendarInfo> ListCalendarByInput(UserInput userInput)
		{
			Dictionary<string, object> args = new Dictionary<string, object>();
			for (int i = 0;i<userInput.Args.Length-1;i++)
			{
				string argName = userInput.Args[i];
				string argValue = userInput.Args[i + 1];
				if (CommandParser.P_ID.Equals(argName) )
				{
					if(uint.TryParse(argValue, out var id))
					{
						args.Add(argName, id);
						i++;
					}
					else
					{
						throw new Exception(MSG_WARN_ID);
					}

				}
				else if (CommandParser.P_ST.Equals(argName) || CommandParser.P_ET.Equals(argName))
				{
					if (DateTime.TryParse(argValue,out var time))
					{
						args.Add(argName,time);
						i++;
					}
					else
					{
						throw new Exception(MSG_WARN_BADTIME);
					}
				}
				else if (CommandParser.P_LV.Equals(argName))
				{
					if (Enum.TryParse<TaskLevelEnum>(argValue, out var taskLevel) && Enum.IsDefined(typeof(TaskLevelEnum), taskLevel)
						&& !int.TryParse(argValue,out var lv))
					{ 
						args.Add(argName, taskLevel);
						i++;
					}
					else
					{
						throw new Exception(MSG_WARN_LEVEL);
					}
				}
			}
			var filters = new List<Func<CalendarInfo, bool>>();
			foreach (var key in args.Keys)
			{
				if (key == CommandParser.P_ET)
				{
					filters.Add((o) => o.EndTime <= (DateTime)args[key]);
				}
				else if (key == CommandParser.P_ST)
				{
					filters.Add((o)=> o.StartTime >= (DateTime)args[key]);
				}
				else if(key == CommandParser.P_ID)
				{
					filters.Add((o)=>o.ID == (uint)args[key]);
				}
				else if (key == CommandParser.P_LV)
				{
					filters.Add((o)=>o.TaskLevel == (TaskLevelEnum)args[key]);
				}
			}
			return _configInfo.CalendarInfos.Where(u => filters.All(f => f(u))).OrderBy(x => x.StartTime).Take(20).ToList();
		}
		private static CalendarInfo QueryCalendarById(uint id)
		{
			return _configInfo.CalendarInfos.FirstOrDefault(x=>x.ID == id);
		}
		private static void InitByNew(UserInput userInput)
		{
			if (userInput.Args != null && userInput.Args.Length > 0)
			{
				throw new Exception(MSG_WARN_INIT);
			}
			try
			{
				File.Delete(_file);
				Init();
			}
			catch(Exception ex )when (!(ex is ExitCommandException))
			{
				throw new Exception(MSG_ERROR_INIT,ex);
			}
		}
		private static void Test(UserInput userInput) 
		{
			PrintInfo(MSG_TEST);
		}
		private static string ReadParamInput()
		{
			string input = Console.ReadLine();
			if (input == null) throw new ExitCommandException();
			input = input.Trim();
			if (CommandParser.CMD_EXIT.Equals(input))
			{
				throw new ExitCommandException();
			}
			return input;
		}
		private static void PrintInfo(string msg) { Console.ForegroundColor = ConsoleColor.Blue; Console.WriteLine(msg); Console.ForegroundColor = ConsoleColor.White; }
		private static void PrintCMD(string msg) { Console.ForegroundColor = ConsoleColor.Cyan; Console.WriteLine(msg); Console.ForegroundColor = ConsoleColor.White; }
		private static void PrintData(string msg) { Console.ForegroundColor = ConsoleColor.Green; Console.WriteLine(msg); Console.ForegroundColor = ConsoleColor.White; }
		private static void PrintError(string msg) { Console.ForegroundColor = ConsoleColor.Red; Console.WriteLine(string.Format(MSG_ERROR,msg)); Console.ForegroundColor = ConsoleColor.White; }
		private static void PrintWarning(string msg) { Console.ForegroundColor = ConsoleColor.Yellow; Console.WriteLine(msg); Console.ForegroundColor = ConsoleColor.White; }
		private static void Save()
		{
			_configInfo.LastModifyTime = DateTime.Now;
			using (var fs = new FileStream(_file,FileMode.Create,FileAccess.Write))
			{
				JsonSerializer.Serialize(fs,_configInfo,new JsonSerializerOptions {WriteIndented = true});
			}
		}
		private static void Load()
		{
			using (var fs = new FileStream(_file, FileMode.Open, FileAccess.Read, FileShare.Read))
			{
				_configInfo = JsonSerializer.Deserialize<ConfigInfo>(fs)??new ConfigInfo();
			}
		}
		private static void Init()
		{
			if (!File.Exists(_file))
			{
				PrintInfo(MSG_INIT);
				PrintCMD(MSG_INIT_NAME);
				bool flag = true;
				string inputUserName = string.Empty;
				_configInfo = new ConfigInfo();
				while (flag)
				{
					inputUserName = Console.ReadLine()?.Trim();
					if (inputUserName == null) throw new ExitCommandException();
					flag = !Regex.IsMatch(inputUserName, REG_USERNAME, RegexOptions.IgnoreCase);
					if (flag) PrintWarning(string.Format(MSG_WARN_NAME, inputUserName));
				}
				_configInfo.UserName = inputUserName;
				_configInfo.LoginTime = DateTime.Now;
				_configInfo.LastModifyTime = DateTime.Now;
				Save();
				PrintInfo(MSG_INIT_F);
			}
			else
			{
				Load();
			}
		}
	}
	public enum TimeUnitEnum
	{
		Millisecond, // 0
		Second,      // 1
		Minute,      // 2
		Hour,        // 3
		Day,         // 4
	}
	public enum TaskLevelEnum
	{
		Low,
		Middle,
		High
	}
	public enum CommandTypeEnum
	{
		List,
		Init,
		Add,
		Delete,
		Edit,
		Query,
		Test,
		None
	}
	public sealed class ExitCommandException : Exception
	{
		public ExitCommandException() : base("退出程序！") { }
	}
	public class ConfigInfo
	{
		private string _userName;
		public string UserName
		{
			get { return _userName; }
			set { _userName = value; }
		}
		private DateTime _loginTime;
		public DateTime LoginTime
		{
			get { return _loginTime; }
			set { _loginTime = value; }
		}
		private DateTime _lastModifyTime;
		public DateTime LastModifyTime
		{
			get { return _lastModifyTime; }
			set { _lastModifyTime = value; }
		}
		private List<CalendarInfo> _calendarInfos = new List<CalendarInfo>();
		public List<CalendarInfo> CalendarInfos
		{
			get { return _calendarInfos; }
			set { _calendarInfos = value; }
		}
		public ConfigInfo()
		{

		}
		public ConfigInfo(string _userName, DateTime _loginTime)
		{
			this._userName = _userName;
			this._loginTime = _loginTime;
		}
	}
	public class CalendarInfo
	{
		private string msgFormat = "ID：{0}" + Environment.NewLine
			+ "标题：{1}" + Environment.NewLine
			+ "开始时间：{2}" + Environment.NewLine
			+ "结束时间：{3}" + Environment.NewLine
			+ "持续时间：{4}" + Environment.NewLine
			+ "优先级：{5}" + Environment.NewLine
			+ "内容：{6}";
		private uint _id;
		public uint ID
		{
			get { return _id; }
			set { _id = value; }
		}
		private string _title;
		public string Title
		{
			get { return _title; }
			set { _title = value; }
		}
		private DateTime _startTime;
		public DateTime StartTime
		{
			get { return _startTime; }
			set { _startTime = value; }
		}
		private DateTime _endTime;
		public DateTime EndTime
		{
			get { return _endTime; }
			set { _endTime = value; }
		}
		private TaskLevelEnum _taskLevel;
		public TaskLevelEnum TaskLevel
		{
			get { return _taskLevel; }
			set { _taskLevel = value; }
		}
		private string _details;
		public string Details
		{
			get { return _details; }
			set { _details = value; }
		}
		public bool Expired
		{
			get { return DateTime.Now > _endTime; }
		}
		public double GetDuration(TimeUnitEnum timeUnit = TimeUnitEnum.Millisecond)
		{
			if (_startTime > _endTime)
			{
				return 0d;
			}
			TimeSpan diff = _endTime - _startTime;
			switch (timeUnit)
			{
				case TimeUnitEnum.Millisecond:
					return diff.TotalMilliseconds;
				case TimeUnitEnum.Second:
					return diff.TotalSeconds;
				case TimeUnitEnum.Minute:
					return diff.TotalMinutes;
				case TimeUnitEnum.Hour:
					return diff.TotalHours;
				case TimeUnitEnum.Day:
					return diff.TotalDays;
				default:
					throw new ArgumentException("未知参数");
			}
		}
		public CalendarInfo()
		{

		}
		public CalendarInfo(string title, DateTime startTime, DateTime endTime, TaskLevelEnum taskLevel, string details)
		{
			this._title = title;
			this._startTime = startTime;
			this._endTime = endTime;
			this._taskLevel = taskLevel;
			this._details = details;
		}
		public override string ToString()
		{
			return String.Format(msgFormat, _id, _title, _startTime, _endTime, $"{GetDuration(TimeUnitEnum.Hour):F2}", _taskLevel.ToString(), _details);
		}
	}
	public class UserInput
	{
		public CommandTypeEnum CommandType
		{
			get;
			set;
		}
		public string[] Args
		{
			get;
			set;
		}
	}
	public static class CommandParser
	{
		//命令
		public const string CMD_LIST = "list";
		public const string CMD_INIT = "init";
		public const string CMD_ADD = "add";
		public const string CMD_DELETE = "del";
		public const string CMD_EDIT = "edit";
		public const string CMD_QUERY = "query";
		public const string CMD_TEST = "test";
		public const string CMD_EXIT = "exit";
		// 参数
		public const string P_ST = "-st";
		public const string P_ET = "-et";
		public const string P_ID = "-id";
		public const string P_OFFSET = "-offset";
		public const string P_TITLE = "-title";
		public const string P_LV = "-level";
		public const string P_DETAILS = "-details";
		// 消息
		private const string MSG_WARN_DETAILS_RP = "参数-details重复。";
		private const string MSG_WARN_ID_RP = "参数-id重复";
		private const string MSG_WARN_ENDTIME_RP = "结束时间-et重复";
		private const string MSG_WARN_STARTTIME_RP = "开始时间-st重复";
		private const string MSG_WARN_LEVEL_RP = "优先级-level重复";
		private const string MSG_WARN_TITLE_RP = "参数-title重复";
		public static UserInput Parse(string input)
		{
			if (input == null) throw new ExitCommandException();
			string[] parts = input.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
			if (parts.Length == 0)
			{
				throw new Exception("错误的命令格式。");
			}
			UserInput userInput = new UserInput();
			switch (parts[0])
			{
				case CMD_LIST:
					userInput.CommandType = CommandTypeEnum.List;
					break;
				case CMD_INIT:
					userInput.CommandType = CommandTypeEnum.Init;
					break;
				case CMD_ADD:
					userInput.CommandType = CommandTypeEnum.Add;
					break;
				case CMD_EDIT:
					userInput.CommandType = CommandTypeEnum.Edit;
					break;
				case CMD_DELETE:
					userInput.CommandType = CommandTypeEnum.Delete;
					break;
				case CMD_QUERY:
					userInput.CommandType = CommandTypeEnum.Query;
					break;
				case CMD_TEST:
					userInput.CommandType = CommandTypeEnum.Test;
					break;
				case CMD_EXIT:
					throw new ExitCommandException();
				default:
					userInput.CommandType = CommandTypeEnum.None;
					break;
			}
			string[] args = null;
			if (parts.Length > 1)
			{
				args = new string[parts.Length - 1];
				Array.Copy(parts, 1, args, 0, args.Length);
				bool isKey = false;
				Dictionary<string, string> tmpKeys = new Dictionary<string, string>();
				string lastKey = string.Empty;
				for (int i = 0; i < args.Length; i++)
				{
					if (new string[] { P_DETAILS, P_ET, P_ID, P_LV, P_OFFSET, P_ST, P_TITLE }.Contains(args[i]))
					{
						//if (tmpKeys.ContainsKey(args[i]))
						//{
						//	lastKey = string.Empty;
						//	continue;
						//}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_DETAILS)
						{
							throw new Exception(MSG_WARN_DETAILS_RP);
						}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_TITLE)
						{
							throw new Exception(MSG_WARN_TITLE_RP);
						}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_LV)
						{
							throw new Exception(MSG_WARN_LEVEL_RP);
						}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_ID)
						{
							throw new Exception(MSG_WARN_ID_RP);
						}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_ST)
						{
							throw new Exception(MSG_WARN_STARTTIME_RP);
						}
						if (tmpKeys.ContainsKey(args[i]) && args[i] == P_ET)
						{
							throw new Exception(MSG_WARN_ENDTIME_RP);
						}
						isKey = true;
						tmpKeys[args[i]] = null;
						lastKey = args[i];
					}
					else
					{
						isKey = false;
					}
					if (!isKey && tmpKeys.Count == 0)
					{
						throw new Exception("错误的命令格式。");
					}
					if (!isKey)
					{
						if (tmpKeys.ContainsKey(lastKey))
						{
							if (tmpKeys[lastKey] == null)
							{
								tmpKeys[lastKey] = args[i];
							}
							else
							{
								tmpKeys[lastKey] += $" {args[i]}";
							}
						}
					}

				}
				List<string> finalArgs = new List<string>();
				foreach (var key in tmpKeys.Keys)
				{
					finalArgs.Add(key);
					if (tmpKeys[key] != null)
					{
						finalArgs.Add(tmpKeys[key]);
					}
				}
				args = finalArgs.ToArray();
			}
			userInput.Args = args;
			return userInput;
		}
	}

}
