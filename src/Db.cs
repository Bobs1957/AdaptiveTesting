using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AdaptiveTesting
{
	public static class Db
	{
		public static string ConnectionString = @"Data Source=localhost\SQLEXPRESS;Initial Catalog=AdaptiveTestingDB;Integrated Security=True;TrustServerCertificate=True";
	}
}
