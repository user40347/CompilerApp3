program Demo;
type
  Point = record
    x, y: integer;
    tag: char;
  end;
var
  p: Point;
  total: real;
{Just text}
// line comment test
begin
  p.x := 100;
  p.y := p.x + 5;
  with p do
    total := x * 2 + y / 4
end.
