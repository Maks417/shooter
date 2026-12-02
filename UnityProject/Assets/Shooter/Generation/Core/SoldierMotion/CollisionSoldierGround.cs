#nullable enable
using System;using System.Collections.Generic;using Shooter.Generation;using Shooter.Generation.Environment;
namespace Shooter.Generation
{
    /// <summary>Cosmetic support from the exact installed axis-aligned gameplay boxes plus its explicit y=0 foundation.
    /// Never raycasts new geometry or modifies the authority root.
    /// ADR-133: the gameplay boxes are bucketed once into a 4 m XZ grid, so a foot sample tests only the boxes over its
    /// cell (same boxes, same result) instead of every box through a boxed enumerator.</summary>
    public sealed class CollisionSoldierGround:ISoldierGround
    {
        public const float CellMeters=4f;
        private readonly CollisionBox[] boxes;
        private readonly Dictionary<long,int[]> cells=new Dictionary<long,int[]>();
        public float ReferenceHeight { get; set; }
        public CollisionSoldierGround(IReadOnlyList<CollisionBox> boxes)
        {
            if(boxes==null)throw new ArgumentNullException(nameof(boxes));
            var gameplay=new List<CollisionBox>(boxes.Count);
            for(int i=0;i<boxes.Count;i++)if(boxes[i].Gameplay)gameplay.Add(boxes[i]);
            this.boxes=gameplay.ToArray();
            var buckets=new Dictionary<long,List<int>>();
            for(int b=0;b<this.boxes.Length;b++)
            {
                var box=this.boxes[b];
                int x0=Cell(box.Center.X-box.Size.X*.5f),x1=Cell(box.Center.X+box.Size.X*.5f);
                int z0=Cell(box.Center.Z-box.Size.Z*.5f),z1=Cell(box.Center.Z+box.Size.Z*.5f);
                for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++)
                {
                    long key=Key(x,z);
                    if(!buckets.TryGetValue(key,out var list))buckets[key]=list=new List<int>(4);
                    list.Add(b);
                }
            }
            foreach(var pair in buckets)cells[pair.Key]=pair.Value.ToArray();
        }
        private static int Cell(float v)=>(int)Math.Floor(v/CellMeters);
        private static long Key(int x,int z)=>((long)x<<32)^(uint)z;
        public bool TrySample(float x,float z,out float y)
        {
            y=float.MinValue;
            if(Math.Abs(x)<=CompoundPlan.MapHalfExtent&&Math.Abs(z)<=CompoundPlan.MapHalfExtent&&ReferenceHeight>=-.05f&&ReferenceHeight<=.4f)y=0;
            if(!cells.TryGetValue(Key(Cell(x),Cell(z)),out var candidates))return y!=float.MinValue;
            for(int i=0;i<candidates.Length;i++)
            {
                var box=boxes[candidates[i]];
                if(Math.Abs(x-box.Center.X)>box.Size.X*.5f||Math.Abs(z-box.Center.Z)>box.Size.Z*.5f)continue;
                float top=box.Center.Y+box.Size.Y*.5f;
                if(top<=ReferenceHeight+.25f&&top>=ReferenceHeight-.5f&&top>y)y=top;
            }
            return y!=float.MinValue;
        }
    }
}
