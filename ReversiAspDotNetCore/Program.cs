using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ReversiAspDotNetCore
{
    /// @brief ASP.NET Core アプリケーションの起動処理
    public class Program
    {
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		ホストを作成して Web アプリケーションを起動する
		///	@param[in]	args	起動時に渡された引数
		////////////////////////////////////////////////////////////////////////////////
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

		////////////////////////////////////////////////////////////////////////////////
		///	@brief		起動引数を使って ASP.NET Core のホストビルダーを作る
		///	@param[in]	args	ホスト設定に渡す起動引数
		///	@return	Startup を使うホストビルダー
		////////////////////////////////////////////////////////////////////////////////
        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                });
    }
}
