using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.Serialization.Json;
using LocalShot;

class LanguageRegression {
    static StringBuilder report=new StringBuilder();
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);
        report.AppendLine("PASS "+name);
    }
    static Preferences Decode(byte[] data){
        using(var stream=new MemoryStream(data))
            return (Preferences)new DataContractJsonSerializer(typeof(Preferences)).ReadObject(stream);
    }
    [STAThread] static int Main(string[] args){
        Native.EnableDpi();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        Directory.CreateDirectory(args[0]);
        try{
            Check(Decode(Encoding.UTF8.GetBytes("{\"Hotkey\":\"PrintScreen\"}")).Language=="ru","Legacy profiles keep Russian");
            using(ShotApp app=new ShotApp(false,true))
            using(PinForm pin=new PinForm(null,new Bitmap(120,80))){
                try{
                    pin.Show();
                    var tray=(NotifyIcon)typeof(ShotApp).GetField("tray",Private).GetValue(app);
                    foreach(string lang in new[]{"ru","en","ru"}){
                        typeof(ShotApp).GetMethod("ApplyLanguage",Private).Invoke(app,new object[]{lang});
                        bool en=lang=="en";
                        Check(tray.ContextMenuStrip.Items[0].Text==(en?"New screenshot":"Новый скриншот"),"Tray "+lang);
                        Check(pin.ContextMenuStrip.Items[0].Text.StartsWith(en?"Copy":"Копировать"),"Pinned screenshot "+lang);
                        using(var cfg=new SettingsForm(app.Settings)){
                            cfg.Show();Application.DoEvents();
                            Check(cfg.SelectedLanguage==lang&&cfg.Text.StartsWith(en?"Settings":"Настройки"),"Settings "+lang);
                            cfg.LanguagePicker.SelectedItem=en?"Русский":"English";
                            Check(cfg.SelectedLanguage!=lang&&app.Settings.Language==lang&&Strings.LanguageCode==lang,"Edits stay local until Save");
                            cfg.Close();
                        }
                        using(var stream=new MemoryStream()){
                            new DataContractJsonSerializer(typeof(Preferences)).WriteObject(stream,app.Settings);
                            Check(Decode(stream.ToArray()).Language==lang,"Preferences round trip "+lang);
                        }
                        using(var doc=new ShotDocument(new Bitmap(600,400)))
                        using(var editor=new EditorForm(null,doc,Rectangle.Empty,new Rectangle(1,1,599,399),true)){
                            var hints=(string[])typeof(EditorForm).GetField("hintNames",Private).GetValue(editor);
                            Check(hints.Length==19&&hints[18]==(en?"Redact":"Скрыть данные"),"Editor hints "+lang);
                        }
                        using(var open=new OpenFileDialog{Filter=Strings.ImageFilter})
                        using(var save=new SaveFileDialog{Filter=Strings.SaveFilter})
                            Check(open.Filter.Split('|').Length==4&&save.Filter.Split('|').Length==6,"File filters "+lang);
                        foreach(var p in typeof(Strings).GetProperties(BindingFlags.Static|BindingFlags.Public)){
                            string value=(string)p.GetValue(null,null);
                            Check(!String.IsNullOrEmpty(value)&&(!en||!System.Text.RegularExpressions.Regex.IsMatch(value,@"\p{IsCyrillic}")),lang+" "+p.Name);
                        }
                    }
                }finally{pin.Close();app.ExitThread();}
            }
            return 0;
        }catch(Exception ex){report.AppendLine(ex.ToString());return 1;}
        finally{File.WriteAllText(Path.Combine(args[0],"language.txt"),report.ToString());}
    }
}
