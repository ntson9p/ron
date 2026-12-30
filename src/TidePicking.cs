using Godot;
using System;
using System.Collections;
using System.Collections.Generic;
namespace Farwater;

internal partial class Battle
{
    internal partial class Tide
    {
        // Picking needs all cut triangles, including those behind the current
        // openings. Positions stay at the exact precision used by the cutter.
        sealed class PickSurface : IReadOnlyList<Vector3>
        {
            List<Vector3> raw=new(16384);
            Vector3[] points;
            ushort[] index;
            public int Count=>raw?.Count??index.Length;
            public Vector3 this[int i]=>raw!=null?raw[i]:points[index[i]];
            public void Add(Vector3 p)=>raw.Add(p);
            public void Compact(){
                if(raw.Count>240000){raw.TrimExcess();return;}
                // Reuse the front of the input array for the unique positions.
                // Cache collisions produce extra entries, never mixed points.
                var table=System.Buffers.ArrayPool<int>.Shared.Rent(8192);
                try{
                    Array.Clear(table,0,8192);
                    var order=new ushort[raw.Count];
                    int unique=0;
                    for(int i=0;i<raw.Count;i++){
                        var v=raw[i];
                        int key=v.GetHashCode()&8191;
                        int k=table[key]-1;
                        if(k<0||raw[k]!=v){
                            if(unique==65536){
                                // Restore the already processed prefix from
                                // high to low before retaining a large mesh.
                                for(int j=i-1;j>=0;j--)raw[j]=raw[order[j]];
                                raw.TrimExcess();return;
                            }
                            k=unique++;table[key]=unique;raw[k]=v;
                        }
                        order[i]=(ushort)k;
                    }
                    points=new Vector3[unique];
                    raw.CopyTo(0,points,0,unique);index=order;raw=null;
                }finally{System.Buffers.ArrayPool<int>.Shared.Return(table);}
            }
            public IEnumerator<Vector3> GetEnumerator(){
                for(int i=0;i<Count;i++)yield return this[i];
            }
            IEnumerator IEnumerable.GetEnumerator()=>GetEnumerator();
        }
    }
}
