# Demo robot (already open) driven through the field's pieces, stepped, then: sunk pieces, top speeds. Exits without saving.
cd "$(dirname "$0")"; . ./lib.sh
st(){ echo $1 > ../../Temp/steps.txt; call cs/t_step.cs 200 || echo "$R"; }
f(){ echo "$2" > ../../Temp/$1.txt; u cs/$3.cs | cut -c1-260 | head -${4:-3}; }
n(){ for i in $(seq 1 $1); do st 30; done; }
f gameflow open t_gameflow; n 3; f gameflow start t_gameflow; n 28; f physwatch start t_physwatch
f pinstuck "hold W I" t_pinstuck; n 20; f pinstuck let t_pinstuck; f pinstuck "hold RightArrow" t_pinstuck; n 10; f pinstuck let t_pinstuck; f pinstuck "hold W" t_pinstuck; n 20; f pinstuck let t_pinstuck
f pinstuck "hold S" t_pinstuck; n 12; f pinstuck let t_pinstuck; n 12
f physwatch read t_physwatch 8; f pinstuck check t_pinstuck 6; f gameflow exit t_gameflow
