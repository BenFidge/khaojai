using UIKit;
using Vision;
using KhaoJai.Core;

namespace KhaoJai.App;

internal sealed class PhotoStudy : StudyPage
{
    readonly bool paper;
    readonly Entry target = new() { Placeholder="Thai target", MaxLength=120 };
    readonly Editor draft = new() { Placeholder="Check or type Thai", MaxLength=2000, HeightRequest=110 };
    readonly Label status = Text("");
    readonly Image preview = new() { Aspect=Aspect.AspectFit };
    readonly Label overlay = new() { FontSize=54, TextColor=Colors.Teal, HorizontalTextAlignment=TextAlignment.Center,
        VerticalTextAlignment=TextAlignment.Center,Opacity=.55 };
    int generation;
    UIImagePickerController? picker;

    public PhotoStudy(bool paper) : base(paper ? "Paper comparison" : "Printed Thai")
    {
        this.paper = paper;
        Body.Add(Text(paper ? "Choose one line. Compare visually only. A photo cannot show stroke order." :
            "Signs, menus and documents · select only text you have permission to use. Recognition stays on this iPhone."));
        Body.Add(Text("Move and scale in the picker. Leave this page to discard. Originals remain in Photos.","Caption"));
        Body.Add(ActionButton("Choose and crop",()=>Pick(false)));
        Body.Add(ActionButton("Use camera",()=>Pick(true)));
        Body.Add(status);
        var frame = new Grid { HeightRequest=220, Children={ preview } };
        if (paper)
        {
            Body.Add(target);
            target.TextChanged += (_,e)=>overlay.Text=e.NewTextValue;
            frame.Add(overlay);
            Body.Add(ActionButton("Toggle model",()=>overlay.IsVisible=!overlay.IsVisible));
            var size = new Slider { Minimum=16,Maximum=110,Value=54 };
            SemanticProperties.SetDescription(size,"Model size");
            size.ValueChanged += (_,e)=>overlay.FontSize=e.NewValue;
            Body.Add(size);
            draft.Placeholder="Your transcription or correction";
        }
        Body.Add(frame);
        Body.Add(ActionButton("Reject and clear",Discard));
        Body.Add(draft);
        if (paper) Body.Add(ActionButton("Compare text",()=>status.Text=string.IsNullOrWhiteSpace(target.Text) ? "Enter a target first." :
            target.Text==draft.Text ? "Transcription matches the target. Ink ungraded." : "Compare each mark with the target. Ink ungraded."));
        else
        {
            Body.Add(Link("Explore corrected Thai",()=>new LocalSentence(draft.Text ?? "")));
            Body.Add(ActionButton("Share corrected text",async ()=>
            {
                if (string.IsNullOrWhiteSpace(draft.Text)) return;
                try { await Share.Default.RequestAsync(new ShareTextRequest { Text=draft.Text,Title="Share Thai text" }); }
                catch { status.Text="Sharing unavailable. Your draft is still here."; }
            }));
        }
    }

    internal void Discard()
    {
        generation++;
        preview.Source=null;
        draft.Text=target.Text=status.Text="";
    }

    protected override void OnDisappearing()
    {
        if (picker == null) Discard();
        base.OnDisappearing();
    }

    void Pick(bool camera)
    {
        if (picker != null) return;
        var source = camera ? UIImagePickerControllerSourceType.Camera : default; // Native editing picker defaults to the library.
        var host = Platform.GetCurrentUIViewController();
        if (host == null || !UIImagePickerController.IsSourceTypeAvailable(source))
        {
            status.Text="Source unavailable. Choose a photo or type instead.";
            return;
        }
        Discard();
        picker = new() { SourceType=source, AllowsEditing=true };
        picker.Canceled += (_,_)=>Close();
        picker.FinishedPickingMedia += async (_,e)=>
        {
            var photo=e.EditedImage ?? e.OriginalImage;
            Close();
            if (photo == null) return;
            var ticket=++generation;
            try
            {
                using var renderer = new UIGraphicsImageRenderer(new CoreGraphics.CGSize(512,512));
                using var normalized=renderer.CreateImage(_=>photo.Draw(new CoreGraphics.CGRect(0,0,512,512)));
                using var data=normalized.AsJPEG(.92f);
                var buffer=data!.ToArray();
                preview.Source=ImageSource.FromStream(()=>new MemoryStream(buffer,false));
                if (paper) return;
                status.Text="Reading locally…";
                var before=draft.Text;
                var result=await Task.Run(()=>Read(normalized));
                if (ticket != generation) return;
                if (draft.Text==before) draft.Text=result;
                status.Text=result.Length==0 ? "No Thai result. Check the crop or type manually." : "Unverified text. Check every line.";
            }
            catch { if(ticket==generation) status.Text="Cannot read this image. Try another crop or type manually."; }
        };
        host.PresentViewController(picker,true,null);
    }

    void Close()
    {
        picker?.DismissViewController(true,null);
        picker=null;
    }

    static string Read(UIImage photo)
    {
        using var request=new VNRecognizeTextRequest(null) { RecognitionLevel=VNRequestTextRecognitionLevel.Accurate };
        var languages=request.GetSupportedRecognitionLanguages(out var error);
        var thai=languages?.FirstOrDefault(l=>l.ToString().StartsWith("th-",StringComparison.Ordinal));
        if (error!=null || thai==null) return "";
        request.RecognitionLanguages=[thai];
        using var handler=new VNImageRequestHandler(photo.CGImage!,new VNImageOptions());
        if (!handler.Perform([request],out _)) return "";
        var lines=request.GetResults<VNRecognizedTextObservation>() ?? [];
        return new string(string.Join("\n",lines.Select(l=>l.TopCandidates(1).FirstOrDefault()?.String)
            .Where(s=>s?.Any(c=>c is >= 'ก' and <= '๛')==true)).Take(2000).ToArray());
    }
}

internal sealed class LocalSentence : StudyPage
{
    internal void Clear() { ReleaseSentence(); Body.Clear(); Body.Add(Text("Reading closed")); }
    public LocalSentence(string text) : base("Local reading")
    {
        if (string.IsNullOrWhiteSpace(text)) Body.Add(Text("Enter Thai first."));
        else Present(ThaiAnalysis.Parse(text),localOnly:true);
    }
}


