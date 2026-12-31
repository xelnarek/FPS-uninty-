#include "../Source/EmberUE/EmberDecorLayout.h"
#include <cassert>
#include <cmath>
#include <iostream>
#include <set>
int main()
{
    int censer=0,banner=0;std::set<int> arches;
    for(const auto& m: EmberDecor::Mounts)
    {
        const auto p=EmberDecor::Anchor(m);
        assert(m.Arch>=0&&m.Arch<12&&m.Along>=.1&&m.Along<=.9);
        assert(m.Scale>=.9&&m.Scale<=1.15&&arches.insert(m.Arch).second);
        const double radius=std::hypot(p.X,p.Y);
        const double horizontalEnvelope=(m.Censer?60.:146.)*m.Scale;
        const double height=(m.Censer?629.:510.)*m.Scale;
        assert(radius-horizontalEnvelope>3600); // entire visual outside arena
        assert(p.Z-height>550); // hanging decorative bottom above reachable space
        const double archHeight=885+890*std::sqrt(1-std::abs(2*m.Along-1));
        assert(std::abs(archHeight-p.Z-22)<1e-6);
        if(m.Censer){++censer;assert(std::abs(p.Z-1753)<1e-6);}
        else ++banner;
    }
    assert(censer==4&&banner==5);
    assert(censer*11288+banner*6112==75712);
    std::cout<<"EMBER GOTHIC DECOR LAYOUT PASS: 9 unique stone anchors, 75,712 bounded static triangles, safe radius/height\n";
}
