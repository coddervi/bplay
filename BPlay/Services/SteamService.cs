using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BPlay.Models;
namespace BPlay.Services;
public class SteamService {
 public async Task<string?> LoginAsync() {
  const int port=48731; using var listener=new HttpListener();
  string callback="http://127.0.0.1:"+port+"/"; listener.Prefixes.Add(callback); listener.Start();
  string url="https://steamcommunity.com/openid/login?openid.ns=http://specs.openid.net/auth/2.0&openid.mode=checkid_setup&openid.return_to="+Uri.EscapeDataString(callback)+"&openid.realm="+Uri.EscapeDataString(callback)+"&openid.identity=http://specs.openid.net/auth/2.0/identifier_select&openid.claimed_id=http://specs.openid.net/auth/2.0/identifier_select";
  Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
  var ctx=await listener.GetContextAsync().WaitAsync(TimeSpan.FromMinutes(3));
  var values=System.Web.HttpUtility.ParseQueryString(ctx.Request.Url?.Query??"");
  string? claimed=values["openid.claimed_id"]; bool valid=false;
  if(values["openid.mode"]=="id_res"&&claimed!=null){
   var form=new List<KeyValuePair<string,string>>();
   foreach(string? key in values.AllKeys) if(key!=null&&key.StartsWith("openid.",StringComparison.Ordinal)&&key!="openid.mode") form.Add(new(key,values[key]??""));
   form.Add(new("openid.mode","check_authentication"));
   using var http=new HttpClient();
   var verify=await http.PostAsync("https://steamcommunity.com/openid/login",new FormUrlEncodedContent(form));
   valid=verify.IsSuccessStatusCode&&(await verify.Content.ReadAsStringAsync()).Contains("is_valid:true",StringComparison.OrdinalIgnoreCase);
  }
  var html=Encoding.UTF8.GetBytes(valid?"<html><body style='background:#15151d;color:white;font-family:sans-serif'><h2>Steam connected. Close this tab.</h2></body></html>":"<html><body style='background:#15151d;color:white;font-family:sans-serif'><h2>Steam login could not be verified.</h2></body></html>");
  ctx.Response.ContentType="text/html"; await ctx.Response.OutputStream.WriteAsync(html); ctx.Response.Close();
  if(!valid)return null;
  var match=Regex.Match(claimed!,@"https://steamcommunity.com/openid/id/(\d+)");
  return match.Success?match.Groups[1].Value:null;
 }
 // Public Steam profiles expose the games XML endpoint; no Web API key is needed.
 public async Task<List<Game>> GetGamesAsync(string steamId) {
  using var http=new HttpClient(); http.DefaultRequestHeaders.UserAgent.ParseAdd("BPlay/1.0");
  string xml=await http.GetStringAsync($"https://steamcommunity.com/profiles/{steamId}/games?tab=all&xml=1");
  var doc=XDocument.Parse(xml); var result=new List<Game>();
  foreach(var node in doc.Descendants("game")) {
   string name=(string?)node.Element("name")??"Steam game";
   string app=(string?)node.Element("appID")??(string?)node.Element("appid")??"";
   if(uint.TryParse(app,out uint appId)) {
    decimal hours=decimal.TryParse((string?)node.Element("hoursOnRecord"),System.Globalization.NumberStyles.Any,System.Globalization.CultureInfo.InvariantCulture,out decimal h)?h:0;
    result.Add(new Game{Name=name,SteamAppId=appId,TotalSeconds=(long)(hours*3600)});
   }
  }
  return result;
 }
}