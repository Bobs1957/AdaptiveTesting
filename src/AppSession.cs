using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AdaptiveTesting
{
	public static class AppSession
	{
		public static int UserId { get; set; }
		public static string RoleCode { get; set; }   // student / teacher / admin
		public static string FullName { get; set; }
		public static string Email { get; set; }

		public static void Clear()
		{
			UserId = 0;
			RoleCode = null;
			FullName = null;
			Email = null;
		}
	}
}
