using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JaSeq.Models
{
    public class JwtUserInfoModel
    {
        public int UserIndex { get; set; }
        public string UserID { get; set; }
        public string UserName { get; set; }
        public string UserPhone { get; set; }
        public List<string> Role { get; set; }
        public string UserPath { get; set; }
        public List<string> PathList { get; set; }
        public long exp { get; set; }
    }
}
