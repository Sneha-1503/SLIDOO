using System;
using System.Collections.Generic;

namespace Slidoo
{
    public class ChallengePuzzle
    {
        public int[] board;
        public int[] solutionTiles;
        public int minimumMoves;
        private static int Distance(int position,int tile,int size) => Math.Abs(position/size-tile/size)+Math.Abs(position%size-tile%size);
        public static ChallengePuzzle Generate(int size,int minimum,int maximum,int seed)
        {
            if(size<3 || size>6 || minimum<1 || maximum<minimum)throw new ArgumentException("Invalid challenge puzzle range.");
            var random=new Random(seed);int depth=random.Next(minimum,maximum+1);
            for(int attempt=0;attempt<20000;attempt++)
            {
                var board=new int[size*size];for(int i=0;i<board.Length;i++)board[i]=i;
                int empty=board.Length-1;board[empty]=-1;var path=new List<int>();
                for(int step=0;step<depth;step++)
                {
                    var choices=new List<int>(4);
                    foreach(int pos in new[]{empty-size,empty+size,empty-1,empty+1})
                        if(pos>=0 && pos<board.Length && Distance(pos,empty,size)==1 && Distance(empty,board[pos],size)>Distance(pos,board[pos],size)) choices.Add(pos);
                    if(choices.Count==0)break;
                    int pick=choices[random.Next(choices.Count)];path.Add(board[pick]);
                    board[empty]=board[pick];board[pick]=-1;empty=pick;
                }
                if(path.Count!=depth)continue;
                path.Reverse();var result=new ChallengePuzzle{board=board,solutionTiles=path.ToArray(),minimumMoves=depth};
                if(!result.Validate(size))throw new InvalidOperationException("Puzzle validation failed.");
                return result;
            }
            throw new InvalidOperationException("Could not generate a validated puzzle in this range.");
        }
        public bool Validate(int size)
        {
            var copy=(int[])board.Clone();int empty=Array.IndexOf(copy,-1),lowerBound=0;
            for(int i=0;i<copy.Length;i++)if(copy[i]>=0)lowerBound+=Distance(i,copy[i],size);
            if(lowerBound!=minimumMoves || solutionTiles.Length!=minimumMoves)return false;
            foreach(int tile in solutionTiles)
            {
                int pos=Array.IndexOf(copy,tile);if(pos<0 || Distance(pos,empty,size)!=1)return false;
                copy[empty]=tile;copy[pos]=-1;empty=pos;
            }
            for(int i=0;i<copy.Length-1;i++)if(copy[i]!=i)return false;
            return copy[copy.Length-1]==-1;
        }
    }
}
