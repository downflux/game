using System;
using System.Collections.Generic;
using System.Linq;

namespace DF.Controller.Command.Move;

class Segment(
    DF.Lib.Tween.Base<DF.Lib.Position.Position, DF.Lib.Path.FrameData> p,
    DF.Lib.Position.Position src,
    DF.Lib.Position.Position dst
    ) : DF.Controller.Command.Base, DF.Controller.Command.ICommand
{
    DF.Lib.Position.Position _src = src;
    DF.Lib.Position.Position _dst = dst;

    string _id = Guid.NewGuid().ToString();

    DF.Lib.Tween.Base<DF.Lib.Position.Position, DF.Lib.Path.FrameData> _position = p;

    public override void Execute()
    {
        throw new NotImplementedException();
    }

    public override DF.Lib.State State()
    {
        var s = base.State();
        switch (s)
        {
            case DF.Lib.State.Executing:
                if (this._position.KeyFrames(
                    this._timer().PrevTick(),
                    this._timer().CurrTick()).Any(f => f.D.ID == this._id))
                {
                    this._SetState(DF.Lib.State.Done);
                    return DF.Lib.State.Done;
                }
                return s;
            default:
                return s;
        }
    }
}