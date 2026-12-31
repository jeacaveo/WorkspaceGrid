namespace WorkspaceGrid;
public enum Direction { Left, Down, Up, Right }
public readonly record struct Layout(int Rows,int Columns) {
 public int Count => Rows*Columns;
 public bool Valid => (Rows,Columns) is (2,2) or (2,3) or (3,2) or (2,4) or (4,2) or (3,3);
 public int? Target(int index, Direction direction) {
  if (!Valid || index<0 || index>=Count) return null;
  int r=index/Columns,c=index%Columns;
  switch(direction){case Direction.Left:c--;break;case Direction.Right:c++;break;case Direction.Up:r--;break;case Direction.Down:r++;break;}
  return r<0||r>=Rows||c<0||c>=Columns?null:r*Columns+c;
 }
}
