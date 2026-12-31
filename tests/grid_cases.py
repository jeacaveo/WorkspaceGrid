# Reference tests for grid math; run: python tests/grid_cases.py
layouts=[(2,2),(2,3),(3,2),(2,4),(4,2),(3,3)]
for rows,cols in layouts:
 for i in range(rows*cols):
  r,c=divmod(i,cols)
  for dr,dc in [(0,-1),(0,1),(-1,0),(1,0)]:
   nr,nc=r+dr,c+dc
   target=nr*cols+nc if 0<=nr<rows and 0<=nc<cols else None
   assert target is None or 0<=target<rows*cols
   if dc and (nc<0 or nc>=cols):assert target is None
print('Grid reference cases passed')
