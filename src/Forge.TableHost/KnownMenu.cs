// One transient, match-local capability. VM identities never enter a client frame.
// The only payloads are labels copied verbatim from a previous authorized menu.
internal sealed class KnownMenu
{
    readonly int seat,revision,turn;
    readonly object match,root,host,next;
    readonly (object Card,string Label)[] selected;

    internal KnownMenu(object match,int seat,int revision,int turn,object root,object host,object next,
        (object Card,string Label)[] selected)
    {
        this.match=match; this.seat=seat; this.revision=revision; this.turn=turn;
        this.root=root; this.host=host; this.next=next;
        this.selected=selected.ToArray();
    }

    internal string[]? Reorder(object match,int seat,int revision,int turn,object root,object host,
        object current,object[] offered)
    {
        if(!ReferenceEquals(this.match,match) || this.seat!=seat || this.revision!=revision ||
           this.turn!=turn || !ReferenceEquals(this.root,root) || !ReferenceEquals(this.host,host) ||
           !ReferenceEquals(next,current) || selected.Length!=offered.Length ||
           selected.Length is <1 or >2) return null;

        string[] labels=new string[offered.Length];
        var used=new bool[selected.Length];
        for(int i=0;i<offered.Length;i++){
            int k=Array.FindIndex(selected,row=>ReferenceEquals(row.Card,offered[i]));
            if(k<0 || used[k] || offered[i]==null || !selected[k].Label.StartsWith("look:card:",StringComparison.Ordinal))
                return null;
            used[k]=true;
            labels[i]=selected[k].Label;
        }
        return labels;
    }
}
