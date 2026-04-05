using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Windows;
using System.Globalization;  // <-- ÃÖÝ åÐÇ ÇáÓØÑ
using System.Threading;      // <-- ÃÖÝ åÐÇ ÇáÓØÑ

namespace AccountingApp
{
    public partial class App : Application
    {
        public App()
        {
            // --- ÃÖÝ åÐÇ ÇáßæÏ åäÇ ---
            var culture = new CultureInfo("en-US");
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            // -------------------------
        }
    }
}