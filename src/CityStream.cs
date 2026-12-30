using System;
using System.IO;

namespace Farwater;

// Godot.FileAccess resolves res:// inside both a source project and a PCK.
// A fixed-size read-ahead block amortizes the managed/native boundary.
internal sealed class CityStream : Stream
{
    readonly Godot.FileAccess file;
    byte[] block=Array.Empty<byte>();
    int index;
    public CityStream(string path){
        file=Godot.FileAccess.Open(path,Godot.FileAccess.ModeFlags.Read)
            ??throw new IOException($"Cannot open {path}: {Godot.FileAccess.GetOpenError()}");
    }
    public override int Read(byte[] bytes,int start,int length)=>Read(bytes.AsSpan(start,length));
    public override int Read(Span<byte> output){
        if(output.IsEmpty)return 0;
        if(index==block.Length){
            block=file.GetBuffer(65536);
            index=0;
        }
        int n=Math.Min(block.Length-index,output.Length);
        block.AsSpan(index,n).CopyTo(output);
        index+=n;
        return n;
    }
    protected override void Dispose(bool disposing){
        if(disposing)file.Dispose();
        base.Dispose(disposing);
    }
    public override bool CanRead=>true;
    public override bool CanSeek=>false;
    public override bool CanWrite=>false;
    public override long Length=>(long)file.GetLength();
    public override long Position{
        get=>(long)file.GetPosition()-block.Length+index;
        set=>throw new NotSupportedException();
    }
    public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
    public override void SetLength(long value)=>throw new NotSupportedException();
    public override void Write(byte[] bytes,int offset,int count)=>throw new NotSupportedException();
    public override void Flush(){}
}
