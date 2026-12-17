# Stage 5.6 · Shadowing with the device voice

Open Explore or a sentence or word practice card. **Listen** uses the Thai voice on the device. **Speed** offers 0.5×, 0.75×, 1×, 1.25× and 1.5×. **Play once** also offers continuous looping or a 2 or 5 second pause between plays. During a pause, “Your turn…” is a cue to speak. No microphone starts automatically.

**Hear word** synthesises the word in isolation. **Practise word** changes the main listening and recording target. A replay of your own word uses the existing assessment boundaries when available. There are no new syllable cuts or estimated timestamps. Speed and repeat affect only the device model. Online voice, take replay and assessment keep their existing behaviour and consent requirements.

Stop works during preparation, playback and the repeat pause. Changing speed, repeat mode or target stops playback. Leaving the page or an audio interruption ends the loop. Settings stay on the current panel. Daily practice stays local. No model files, learner records or session logs are added.

**Reading aids & select Thai** toggles sentence translation, word reading guides and tone hints independently. Word meanings and detailed spelling notes remain available. Select Thai text opens the original text for native selection without the display line breaks. Finish selection restores the formatted label.

## Implementation and checks

Normal single playback keeps the existing speech synthesiser. Other modes render once in memory with the existing local pitch model (up to 32 seconds of source audio) and use AVAudioUnitTimePitch. A played-back callback starts the optional gap. If rendering fails, try a shorter phrase or normal single playback.

Windows Debug and Release solution builds passed with zero warnings and errors. All 155 tests passed with isolated Azurite, none skipped. Logs and exit codes are under KhaoJai.Tests/obj/stage56-*. See [device checks](Device-checks.md) for simulator evidence and remaining listening checks.
