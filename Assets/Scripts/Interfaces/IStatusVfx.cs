using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Incision.Interfaces
{
    public interface IStatusVfx
    {
        public void Play(StatusEffect statusEffect);
        public void Stop();
    }
}
