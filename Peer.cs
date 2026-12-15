using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
record TeamPacket(string Sender,string Team,string Event,string Driver,int Lap,double? Fuel,string[] Order,LapRow[] History,DateTime Utc){public bool Demo{get;init;}}
sealed class Peer:IDisposable {
 readonly UdpClient client;
 readonly IPEndPoint other;
 readonly byte[] key;
 public Peer(int port,IPEndPoint target,string secret){
    if(secret.Length<16)throw new ArgumentException("Use a shared passphrase of 16+ characters");
    key=Rfc2898DeriveBytes.Pbkdf2(secret,"PitWall.team.1"u8,150000,HashAlgorithmName.SHA256,32);
    other=target;client=new UdpClient(port);client.Connect(other);
 }
 public byte[] Pack(TeamPacket p){
    var data=JsonSerializer.SerializeToUtf8Bytes(p);
    if(data.Length>48000)throw new ArgumentException("Team packet too large");
    byte[] buf=new byte[data.Length+28];
    RandomNumberGenerator.Fill(buf.AsSpan(0,12));
    using var cipher=new AesGcm(key,16);
    cipher.Encrypt(buf.AsSpan(0,12),data,buf.AsSpan(28),buf.AsSpan(12,16));
    return buf;
 }
 public TeamPacket Open(byte[] buf){
    if(buf.Length is <29 or >48028)return null;
    try{
        byte[] message=new byte[buf.Length-28];
        using var cipher=new AesGcm(key,16);
        cipher.Decrypt(buf.AsSpan(0,12),buf.AsSpan(28),buf.AsSpan(12,16),message);
        var p=JsonSerializer.Deserialize<TeamPacket>(message);
        return p is {History.Length:<=50,Order.Length:<=64}&&(DateTime.UtcNow-p.Utc).Duration()<TimeSpan.FromSeconds(30)?p:null;
    }catch(Exception e)when(e is CryptographicException or JsonException){return null;}
 }
 public void Send(TeamPacket p){var data=Pack(p);client.Send(data,data.Length);}
 public TeamPacket Receive(){
    IPEndPoint from=null;TeamPacket result=null;
    for(int i=0;i<8&&client.Available>0;i++){
        var next=Open(client.Receive(ref from));
        if(next!=null&&(result==null||next.Utc>result.Utc))result=next;
    }
    return result;
 }
 public void Dispose(){client.Dispose();CryptographicOperations.ZeroMemory(key);}
}
