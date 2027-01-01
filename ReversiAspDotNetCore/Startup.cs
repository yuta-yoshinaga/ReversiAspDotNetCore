using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ReversiAspDotNetCore
{
    /// @brief Web アプリケーションのサービスと要求処理を設定する
    public class Startup
    {
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		設定を受け取り、Configuration プロパティに保持する
		///	@param[in]	configuration	アプリケーション設定
		////////////////////////////////////////////////////////////////////////////////
        public Startup(IConfiguration configuration)
        {
            Configuration = configuration;
        }

        /// @brief コンストラクターで受け取ったアプリケーション設定
        public IConfiguration Configuration { get; }

        // This method gets called by the runtime. Use this method to add services to the container.
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		セッション、メモリーキャッシュ、コントローラーをサービスに登録する
		///	@param[in]	services	サービス登録先
		////////////////////////////////////////////////////////////////////////////////
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddDistributedMemoryCache();
            services.AddSession(options =>
            {
                options.IdleTimeout = TimeSpan.FromMinutes(30);
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            });
            services.AddControllers();
        }

        // This method gets called by the runtime. Use this method to configure the HTTP request pipeline.
		////////////////////////////////////////////////////////////////////////////////
		///	@brief		保護用ヘッダーと HTTPS 判定を含め、静的ファイル、セッション、コントローラーの要求処理を構成する
		///	@param[in]	app	HTTP 要求パイプライン
		///	@param[in]	env	実行環境
		////////////////////////////////////////////////////////////////////////////////
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            // The production proxy speaks HTTPS with browsers and HTTP with this server.
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["Referrer-Policy"] = "same-origin";
                if (string.Equals(context.Request.Headers["X-Forwarded-Proto"].ToString(), "https", StringComparison.OrdinalIgnoreCase))
                    context.Request.Scheme = "https";
                await next();
            });
            app.UseDefaultFiles();
            // Revalidate assets so pages always use files from the same version.
            app.UseStaticFiles(new StaticFileOptions
            {
                OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
            });
            app.UseRouting();
            app.UseSession();
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapGet("/version", async context =>
                {
                    var version = Environment.GetEnvironmentVariable("RENDER_GIT_COMMIT");
                    context.Response.ContentType = "text/plain; charset=utf-8";
                    context.Response.Headers.CacheControl = "no-store";
                    await context.Response.WriteAsync(string.IsNullOrEmpty(version) ? "unknown\n" : version + "\n");
                });
                endpoints.MapControllers();
            });
        }
    }
}
