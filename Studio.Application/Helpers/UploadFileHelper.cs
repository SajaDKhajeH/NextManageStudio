namespace Studio.Application.Helpers
{
    internal class UploadFileHelper
    {
        public enum FileTypes
        {
            UnknownFile = -1,
            Folder = 0,
            Picture = 1,
            Video = 2,
            Audio = 3,
            PowerPoint = 4,
            PDF = 5,
            Word = 7,
            Excel = 11,
            Txt = 12,
            zip_rar = 13
        }

        private static Dictionary<string, FileTypes> Dic_File_Format = new Dictionary<string, FileTypes>()
            {
                {".art", FileTypes.Picture},
                {".rf",  FileTypes.Picture},
                {".ras", FileTypes.Picture},
                {".qtif",FileTypes.Picture},
                {".qti", FileTypes.Picture},
                {".ppm", FileTypes.Picture},
                {".pnz", FileTypes.Picture},
                {".pntg",FileTypes.Picture},
                {".pnt", FileTypes.Picture},
                {".pnm", FileTypes.Picture},
                {".png", FileTypes.Picture},
                {".pict",FileTypes.Picture},
                {".pic", FileTypes.Picture},
                {".pgm", FileTypes.Picture},
                {".pct", FileTypes.Picture},
                {".pbm", FileTypes.Picture},
                {".mac", FileTypes.Picture},
                {".jpg", FileTypes.Picture},
                {".jpeg",FileTypes.Picture},
                {".jpe", FileTypes.Picture},
                {".jfif",FileTypes.Picture},
                {".ief", FileTypes.Picture},
                {".ico", FileTypes.Picture},
                {".gif", FileTypes.Picture},
                {".dib", FileTypes.Picture},
                {".cod", FileTypes.Picture},
                {".cmx", FileTypes.Picture},
                {".bmp", FileTypes.Picture},
                {".xbm", FileTypes.Picture},
                {".wdp", FileTypes.Picture},
                {".wbmp",FileTypes.Picture},
                {".tiff",FileTypes.Picture},
                {".tif", FileTypes.Picture},
                {".rgb", FileTypes.Picture},
                {".xwd", FileTypes.Picture},
                {".xpm", FileTypes.Picture},
                { ".heic",FileTypes.Picture},
                { ".webp",FileTypes.Picture},


                {".3g2",  FileTypes.Video},
                {".3gp",  FileTypes.Video},
                {".3gp2", FileTypes.Video},
                {".3gpp", FileTypes.Video},
                {".asf",  FileTypes.Video},
                {".asr",  FileTypes.Video},
                {".asx",  FileTypes.Video},
                {".avi",  FileTypes.Video},
                {".dif",  FileTypes.Video},
                {".dv",   FileTypes.Video},
                {".flv",  FileTypes.Video},
                {".IVF",  FileTypes.Video},
                {".lsf",  FileTypes.Video},
                {".lsx",  FileTypes.Video},
                {".m1v",  FileTypes.Video},
                {".m2t",  FileTypes.Video},
                {".m2ts", FileTypes.Video},
                {".m2v",  FileTypes.Video},
                {".m4v",  FileTypes.Video},
                {".mod",  FileTypes.Video},
                {".mov",  FileTypes.Video},
                {".movie",FileTypes.Video},
                {".mp2",  FileTypes.Video},
                {".mp2v", FileTypes.Video},
                {".mp4",  FileTypes.Video},
                {".mp4v", FileTypes.Video},
                {".mpa",  FileTypes.Video},
                {".mpe",  FileTypes.Video},
                {".mpeg", FileTypes.Video},
                {".mpg",  FileTypes.Video},
                {".mpv2", FileTypes.Video},
                {".mqv",  FileTypes.Video},
                {".mts",  FileTypes.Video},
                {".nsc",  FileTypes.Video},
                {".qt",   FileTypes.Video},
                {".ts",   FileTypes.Video},
                {".tts",  FileTypes.Video},
                {".vbk",  FileTypes.Video},
                {".wm",   FileTypes.Video},
                {".wmp",  FileTypes.Video},
                {".wmv",  FileTypes.Video},
                {".wmx",  FileTypes.Video},
                {".wvx",  FileTypes.Video},

                {".aa",  FileTypes.Audio},
                {".AAC", FileTypes.Audio},
                {".aax", FileTypes.Audio},
                { ".ac3",FileTypes.Audio},
                {".ADT", FileTypes.Audio},
                {".ADTS",FileTypes.Audio},
                {".aif", FileTypes.Audio},
                {".aifc",FileTypes.Audio},
                {".aiff",FileTypes.Audio},
                {".au",  FileTypes.Audio},
                {".caf", FileTypes.Audio},
                {".cdda",FileTypes.Audio},
                {".gsm", FileTypes.Audio},
                {".m3u", FileTypes.Audio},
                {".m3u8",FileTypes.Audio},
                {".m4a", FileTypes.Audio},
                {".m4b", FileTypes.Audio},
                {".m4p", FileTypes.Audio},
                {".m4r", FileTypes.Audio},
                {".mid", FileTypes.Audio},
                {".midi",FileTypes.Audio},
                {".pls", FileTypes.Audio},
                {".rmi", FileTypes.Audio},
                {".rpm", FileTypes.Audio},
                {".sd2", FileTypes.Audio},
                {".smd", FileTypes.Audio},
                {".smx", FileTypes.Audio},
                {".smz", FileTypes.Audio},
                {".snd", FileTypes.Audio},
                {".mp3", FileTypes.Audio},
                {".ra",  FileTypes.Audio},
                {".ram", FileTypes.Audio},
                {".wav", FileTypes.Audio},
                {".wave",FileTypes.Audio},
                {".wax", FileTypes.Audio},
                {".wma", FileTypes.Audio},
                {".ogg", FileTypes.Audio},

                {".ppt", FileTypes.PowerPoint},
                {".pptx", FileTypes.PowerPoint},
                {".ppsx", FileTypes.PowerPoint},

                {".pdf", FileTypes.PDF},

                {".doc", FileTypes.Word},
                {".docx", FileTypes.Word},

                {".xlsx", FileTypes.Excel},

                {".txt", FileTypes.Txt},

                {".rar", FileTypes.zip_rar},
                {".zip", FileTypes.zip_rar},


            };
        public static FileTypes GetFileTypeByName(string fileName)
        {
            try
            {
                string extention = null;
                if (Path.HasExtension(fileName))
                {
                    extention = Path.GetExtension(fileName);
                }
                else
                {
                    return FileTypes.UnknownFile;
                }
                extention = extention.ToLower();
                if (Dic_File_Format.ContainsKey(extention))
                {
                    return Dic_File_Format[extention];
                }
                else
                {
                    return FileTypes.UnknownFile;
                }
            }
            catch
            {
                return FileTypes.UnknownFile;
            }
        }
    }
}
