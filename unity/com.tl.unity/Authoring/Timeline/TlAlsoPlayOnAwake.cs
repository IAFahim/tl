#if TL_ENTITIES || TL_STANDIN
using Unity.Entities;

namespace Tl.Unity
{
    public struct TlAlsoPlayOnAwake : IBufferElementData
    {
        public int Slot;
    }
}
#endif
