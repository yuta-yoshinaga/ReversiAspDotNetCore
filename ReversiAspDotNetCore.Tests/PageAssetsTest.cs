using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ReversiAspDotNetCore.Tests
{
    public class PageAssetsTest
    {
        private static string WebRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ReversiAspDotNetCore.sln")))
            {
                directory = directory.Parent;
            }
            Assert.NotNull(directory);
            return Path.Combine(directory.FullName, "ReversiAspDotNetCore", "wwwroot");
        }

        [Fact]
        public void EveryFileThePageRefersToExists()
        {
            var root = WebRoot();
            var page = File.ReadAllText(Path.Combine(root, "index.html"));
            var files = Regex.Matches(page, "(?:src|href)=\"\\./([^\"]+)\"").Select(m => m.Groups[1].Value).ToList();

            // The shared page chooses the version, so a new one must not need a change here.
            Assert.Single(files, f => Regex.IsMatch(f, @"^js/jquery-\d+(\.\d+)*\.min\.js$"));
            Assert.All(files, f => Assert.True(File.Exists(Path.Combine(root, f)), "missing " + f));
        }
    }
}
