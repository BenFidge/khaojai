using KhaoJai.Core;
using KhaoJai.Infrastructure;
using LocalAuthentication;

namespace KhaoJai.App;

internal sealed class FieldPage : StudyPage
{
    public FieldPage(StudyHistory history) : base("Everyday Thai")
    {
        #if DEBUG
        if (Foundation.NSProcessInfo.ProcessInfo.Arguments.Contains("--synthetic-motion") && DeviceInfo.DeviceType==DeviceType.Virtual)
        {
            Body.Add(Link("Synthetic ink",()=>new MotionFixture(false)));
            Body.Add(Link("Synthetic articulation",()=>new MotionFixture(true)));
        }
        #endif
        Body.Add(Link("Printed Thai",()=>new PhotoStudy(false)));
        Body.Add(Link("Sound lookup",()=>new FieldSession(history,"Sound lookup")));
        Body.Add(Link("Offline tutor",()=>new FieldSession(history,"Offline tutor")));
        Body.Add(Link("Take turns",()=>new FieldSession(history,"Take turns")));
        Body.Add(Link("Paper comparison",()=>new PhotoStudy(true)));
        Body.Add(Link("Revisit settings",()=>new VisitPage(history)));
        Body.Add(Link("Replay my writing",()=>new LinePractice()));
        Body.Add(Link("Pilot evidence",()=>new FieldSession(history,"Pilot evidence")));
    }
}

internal sealed class VisitPage : StudyPage
{
    public VisitPage(StudyHistory history) : base("Revisit settings")
    {
        var p=Visits.Current;
        var state=Text(Visits.Enabled ? "Reminders on" : "Reminders off");
        Body.Add(state);
        Body.Add(Text("One neutral alert per local day. Open after travel to refresh times. Widgets use only public lessons."));
        Picker Hour(string label,int value)
        {
            Body.Add(Text(label,"Caption"));
            var picker=Options(label,Enumerable.Range(0,24).Select(h=>$"{h:00}:00").ToArray());
            picker.SelectedIndex=value;
            Body.Add(picker);
            return picker;
        }
        var time=Hour("Practice",p.Hour);
        var start=Hour("Quiet from",p.QuietStart);
        var end=Hour("Quiet until",p.QuietEnd);
        Body.Add(ActionButton("Suggest a time",()=>
        {
            var plan=new VisitTime(time.SelectedIndex,start.SelectedIndex,end.SelectedIndex);
            time.SelectedIndex=Enumerable.Range(1,24).Select(i=>(DateTime.Now.Hour+i)%24).FirstOrDefault(plan.Allowed,time.SelectedIndex);
        }));
        Body.Add(ActionButton("Enable or update",async ()=>state.Text=await Visits.Update(new(time.SelectedIndex,start.SelectedIndex,end.SelectedIndex))));
        Body.Add(ActionButton("Pause reminders",async ()=>state.Text=await Visits.Update(off:true)));
        Body.Add(Link("Daily practice",()=>new DailyPracticePage(history)));
    }
}

internal sealed class FieldSession : StudyPage
{
    readonly StudyHistory history;
    readonly Exchange turns=new();
    readonly string mode;
    int version;
    bool dictating;

    public FieldSession(StudyHistory history,string mode) : base(mode)
    {
        this.history=history;
        this.mode=mode;
        Start();
    }

    internal void End()
    {
        version++;
        turns.Stop();
        ReleaseSentence();
        Body.Clear();
        Body.Add(ActionButton("Start again",Start));
    }

    protected override void OnDisappearing()
    {
        if (!dictating) End();
        base.OnDisappearing();
    }

    void Start()
    {
        End();
        Body.Clear();
        if (mode=="Take turns") { Turn(); return; }
        if (mode=="Pilot evidence")
        {
            Body.Add(ActionButton("Check planned recall",async ()=>await Load(false,true)));
            Body.Add(Link("Daily practice",()=>new DailyPracticePage(history)));
            return;
        }
        var input=new Entry { Placeholder=mode=="Sound lookup" ? "Sound guide or IPA" : "Type a Thai word or sentence",MaxLength=180 };
        Body.Add(input);
        var results=new VerticalStackLayout { Spacing=10 };
        if (mode=="Sound lookup")
        {
            Body.Add(Text("Possible matches ignore tone accents. Check the guide and meaning."));
            Body.Add(ActionButton("Find sounds",()=>
            {
                results.Clear();
                foreach (var r in SoundIndex.Find(input.Text ?? ""))
                    results.Add(Link($"{r.Thai} · {r.Guide} · {r.Meaning}",()=>new LocalSentence(r.Thai)));
                if(results.Count==0) results.Add(Text("No supported match"));
            }));
        }
        else
        {
            Body.Add(Text("Local reference · draft readings. Practise the spelling you choose. No grades or saved turns."));
            Body.Add(ActionButton("Explain and practise",()=>Coach(input.Text)));
            Body.Add(ActionButton("Use active words",async ()=>await Load(true,false)));
            Body.Add(ActionButton("Choose an encounter",async ()=>await Load(false,false)));
        }
        Body.Add(results);
    }

    async Task Load(bool words,bool pilot)
    {
        using var auth=new LAContext();
        try
        {
            var (ok,_)=await auth.EvaluatePolicyAsync(LAPolicy.DeviceOwnerAuthentication,"Open private practice");
            if (!ok || Shell.Current.CurrentPage!=this) return;
            var ticket=++version;
            if (pilot)
            {
                var trials=await history.Trials(default,DateTimeOffset.UtcNow);
                if(ticket!=version) return;
                Body.Add(Text($"{trials.Select(t=>t.Thai).Distinct().Count()} planned targets · {trials.Count(t=>t.Response==RecallResponse.Missed)} missed checks"));
                foreach(var line in RecallTrial.Summary(trials)) Body.Add(Text(line));
                Body.Add(Text("Independent transfer and reviewer checks require separate evidence."));
                return;
            }
            var cards=await history.List(default,words);
            if(ticket!=version) return;
            Body.Add(Text("Choose one · difficult items first"));
            var choices=cards.Where(c=>c.State==StudyState.Active && (!words || c.MatchesReading))
                .OrderByDescending(c=>c.NeedsWork).ThenByDescending(c=>c.Visits).Take(10).ToArray();
            foreach(var card in choices) Body.Add(ActionButton(card.Thai,()=>Coach(card.Thai)));
            if(choices.Length==0) Body.Add(Text("No eligible items"));
        }
        catch { End(); }
    }

    async void Coach(string? thai)
    {
        if(string.IsNullOrWhiteSpace(thai)) return;
        End();
        var analysis=ThaiAnalysis.Parse(thai);
        var parts=analysis.Parts.Where(p=>!string.IsNullOrWhiteSpace(p.Text)).ToArray();
        Body.Add(Text(thai,"Section"));
        foreach(var part in parts)
            Body.Add(Text(part.Reading is {} r ? $"{part.Text} · {r.Meaning} · {r.Guide} · {r.Tones}" : $"{part.Text} · reading unresolved"));
        foreach(var note in ThaiLibrary.Notes.Where(n=>parts.Any(p=>p.Text==n.Target)).Take(2))
            Body.Add(Text(note.Body));
        if(Lesson.Forms.Contains(thai)) Body.Add(Text(Lesson.Context(thai)));
        if(parts.Length==0 || parts.Length>20 || parts.Any(p=>p.Reading==null)) return;
        var ticket=version;
        var example=await TutorExamples.Choose(thai,null,false,default);
        if(ticket!=version) return;
        if(example!=null && example.Thai!=thai)
            Body.Add(ActionButton("Try in context · "+example.English,()=>Coach(example.Thai)));
        var exercise=new Rehearsal(parts.Select(p=>p.Text));
        var built=Text("Build the same sequence");
        string assembled="";
        var feedback=Text("");
        Body.Add(built);
        Body.Add(feedback);
        var buttons=new VerticalStackLayout { Spacing=8 };
        Body.Add(buttons);
        foreach(var word in parts.Select(p=>p.Text).Distinct().Order())
            buttons.Add(ActionButton(word,()=>
            {
                if(!exercise.Try(word))
                {
                    feedback.Text=$"Different order. Look for {exercise.Next}. Other sentences stay ungraded.";
                    return;
                }
                assembled+=word;
                built.Text=assembled;
                feedback.Text="";
                if(exercise.Next!=null) return;
                buttons.Clear();
                feedback.Text=$"Sequence matched · {exercise.Retries} retries";
                var recall=new Entry { Placeholder="Type the full line",MaxLength=500 };
                Body.Add(recall);
                Body.Add(ActionButton("Compare spelling",()=>feedback.Text=recall.Text==thai ? "Exact text match" : "Different text · compare with your model"));
            }));
    }

    void Turn()
    {
        Body.Clear();
        Body.Add(Text(turns.ThaiFirst ? "Thai → English" : "English → Thai","Section"));
        Body.Add(Text("Type or dictate with permission. Pass the phone after closing your turn. No saved transcript."));
        Body.Add(ActionButton("I agree to this turn",()=>
        {
            turns.Consent();
            Body.Clear();
            var text=new Entry { Placeholder=turns.ThaiFirst ? "Type Thai" : "Type English",MaxLength=500 };
            var response=Text("");
            Body.Add(text);
            Body.Add(response);
            var practice=new VerticalStackLayout();
            text.TextChanged+=(_,_)=>{ response.Text=""; practice.Clear(); };
            Body.Add(ActionButton("Check or correct",()=>
            {
                var value=text.Text?.Trim() ?? "";
                var thai=turns.ThaiFirst ? value : Lesson.Matches(value,CaptureMode.Say) ? Lesson.Thai : ThaiLibrary.FindEnglish(value)?.Thai;
                practice.Clear();
                var matches=ThaiLibrary.Examples.Where(e=>e.Thai==thai).Select(e=>e.English).Distinct().ToArray();
                response.Text=Lesson.Forms.Contains(thai) ? $"{thai} · {Lesson.English}\n{Lesson.Context(thai!)}" :
                    thai!=null && matches.Length==1 ? $"Draft reference · {thai} · {matches[0]}" : "No unique local translation. Ask the speaker to clarify.";
                if (thai!=null && (Lesson.Forms.Contains(thai) || matches.Length==1))
                    practice.Add(Link("Compare pronunciation locally",()=>new LocalSentence(thai)));
            }));
            Body.Add(practice);
            Body.Add(ActionButton("Pass phone",()=>{ if(turns.Accept(text.Text ?? "")) Turn(); }));
            Body.Add(ActionButton("Dictate this turn",async ()=>
            {
                if (dictating || !turns.Permitted) return;
                var ticket=version;
                dictating=true;
                try
                {
                    var direction=turns.ThaiFirst ? CaptureMode.Listen : CaptureMode.Say;
                    await Navigation.PushAsync(new DictationPage(direction,null,transcript=>
                    {
                        if (ticket==version && turns.Permitted && Shell.Current.CurrentPage==this)
                            text.Text=transcript;
                    }));
                }
                finally { dictating=false; }
            }));
            Body.Add(ActionButton("Stop and clear",End));
        }));
    }
}



