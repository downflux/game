using System.Collections.Generic;
using System.Linq;

namespace DF.Controller.Command;

public class TransitionTable
{
  static Dictionary<DF.Lib.State, bool> _null = new();

  Dictionary<DF.Lib.State, Dictionary<DF.Lib.State, bool>> _transitions = new();

  public TransitionTable(Dictionary<DF.Lib.State, List<DF.Lib.State>> ts)
  {
    foreach (var t in ts)
    {
      this._transitions[t.Key] = new(
        t.Value.Select(
          d => new KeyValuePair<DF.Lib.State, bool>(d, true)));
    }
  }

  public bool Validate(DF.Lib.State src, DF.Lib.State dst)
  {
    return this._transitions.GetValueOrDefault(
      src, TransitionTable._null).GetValueOrDefault(dst, false);
  }
}

public abstract class Base : ICommand
{
  protected DF.Lib.Tween.State _tween = new();
  protected TransitionTable _transitions;

  protected DF.Lib.Timer.D _timer = () => DF.Model.Timer.Server.S();


  // TODO(minkezhang): Pass the transition table.
  public Base() // Dictionary<DF.Lib.State, List<DF.Lib.State>> ts)
  {
    this._tween.Add([
        new(0, DF.Lib.State.Unknown, null),
    ]);
    this._transitions = new TransitionTable(new Dictionary<DF.Lib.State, List<DF.Lib.State>>());
  }

  public virtual DF.Lib.State State() => this._tween.Get(this._timer().CurrTick())!.Value.V;

  protected void _SetState(DF.Lib.State v)
  {
    this._tween.Add([
      new(this._timer().CurrTick(), v, false),
    ]);
  }

  public bool SetState(DF.Lib.State v)
  {
    var is_valid = this._transitions.Validate(this.State(), v);
    if (is_valid)
    {
      this._SetState(v);
    }
    return is_valid;
  }

  public abstract void Execute();

  // TODO(minkezhang): Implement.
  // public abstract void Reconcile();

  public virtual void Cancel()
  {
    this.SetState(DF.Lib.State.Canceled);
  }

  public void Flush()
  {

  }
}
