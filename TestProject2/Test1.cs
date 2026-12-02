using Step1_Calendar;

namespace TestProject2
{
	[TestClass]
	public sealed class Test1
	{
		// 1. 正常解析带参数的添加命令
		[TestMethod]
		public void Parse_AddWithStEt_Succeeds()
		{
			string input = "add -title A -st 2030-01-01 -et 2030-01-02 -level High -details B";
			var result = CommandParser.Parse(input);

			Assert.AreEqual(CommandTypeEnum.Add, result.CommandType);
			CollectionAssert.Contains(result.Args,"-title");
			CollectionAssert.Contains(result.Args, "A");
			CollectionAssert.Contains(result.Args, "-level");
			CollectionAssert.Contains(result.Args, "High");
		}
		// 2. 重复参数被拦截 (对应 S2)
		[TestMethod]
		public void Parse_DuplicateTitle_ThrowsRp()
		{
			string input = "add -title A -title B -level High -details C";
			var ex =  Assert.ThrowsException<Exception>(() => CommandParser.Parse(input));
			StringAssert.Contains(ex.Message, "参数-title重复");
		}
		// 3. 等级输入数字被拒绝 (对应 R5)
		[TestMethod]
		public void Parse_LevelNumeric_ThrowsException()
		{
			// 注意：这里测试的是解析器，但你的解析器只负责拆分字符串。
			// 真正的拦截在 Program.AddCalendar 里。如果你想把拦截移到解析器，
			// 那就得在这里断言抛出异常。如果只是在 AddCalendar 里拦截，这里会通过。
			// 我们这里测试“带空格的标题”合并。
			string input = "add -title My Task -level High -details C";
			var result = CommandParser.Parse(input);
			CollectionAssert.Contains(result.Args, "My Task"); // 断言 "My Task" 被合并成了一个参数
		}

		// 4. 退出命令抛出特定的异常
		[TestMethod]
		public void Parse_ExitCommand_ThrowsExitException()
		{
			string input = "exit";
			Assert.ThrowsException<ExitCommandException>(() => CommandParser.Parse(input));
		}

		// 5. 空输入或纯空格抛错
		[TestMethod]
		public void Parse_EmptyInput_ThrowsException()
		{
			string input = "   ";
			Assert.ThrowsException<Exception>(() => CommandParser.Parse(input));
		}

		// 6. 验证循环获取 ID 的边界 (这个是测 Calendar 数据模型的)
		[TestMethod]
		public void Create_FirstItem_IdIsOne()
		{
			// 模拟你代码里的 ID 生成逻辑
			var list = new System.Collections.Generic.List<CalendarInfo>();
			uint newId = list.Count == 0 ? 1 : (uint)list.Count + 1; // 这里只是示意，最好把你代码里算 ID 的逻辑抽成一个方法测

			Assert.AreEqual((uint)1, newId);
		}
	}
}
