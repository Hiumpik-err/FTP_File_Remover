using FluentFTP;
using System;
using System.Collections.Generic;
using System.Text;

namespace ftp_file_remover.model
{
    public class ElementToDeleteData
    {
        public string Name { get; set; }
        public string RemotePath { get; set; }
        public long SizeFormatted { get; set; }
        public DateTime ModifiedDate { get; set; }
        public FtpObjectType Type { get; set; }
    }
}
