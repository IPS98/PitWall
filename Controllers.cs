using Vortice.DirectInput;
class Controllers:IDisposable {
 IDirectInput8 input;
 readonly List<(Guid id,string label,IDirectInputDevice8 dev)> devices=new();
 public Dictionary<string,string> Labels=new();
 public void Scan(IntPtr hwnd){
    Dispose();Labels.Clear();
    try{
        input=DInput.DirectInput8Create();
        foreach(var spec in input.GetDevices(DeviceClass.GameControl,DeviceEnumerationFlags.AttachedOnly)){
            try{
                var pad=input.CreateDevice(spec.InstanceGuid);
                pad.SetCooperativeLevel(hwnd,CooperativeLevel.Background|CooperativeLevel.NonExclusive);
                pad.SetDataFormat<RawJoystickState>();
                pad.Acquire();
                devices.Add((spec.InstanceGuid,spec.ProductName,pad));
                Labels[spec.InstanceGuid.ToString()]=spec.ProductName;
            }catch{}
        }
    }catch{}
 }
 public HashSet<string> Read(){
    HashSet<string> result=new();
    foreach(var (id,_,device) in devices){
        try{
            if(device.Poll().Failure){device.Acquire();continue;}
            var buttons=device.GetCurrentJoystickState().Buttons;
            for(int n=0;n<buttons.Length;n++)if(buttons[n])result.Add(id+"/"+(n+1));
        }catch{}
    }
    return result;
 }
 public void Dispose(){
    foreach(var (_,_,dev) in devices){dev.Unacquire();dev.Dispose();}
    devices.Clear();input?.Dispose();input=null;
 }
}
