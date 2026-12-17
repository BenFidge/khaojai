Shiberu Thai Word Frequency List 2026
=====================================

https://shiberu.app/thai-frequency-list

The 50,000 most frequent Thai words, most frequent first,
counted by Shiberu with its own word segmenter.

Files
-----

  th-frequency-2026.tsv         UTF-8, tab-separated, one header row
  th-frequency-2026.tsv.gz      the same file, gzip-compressed
  th-frequency-2026-README.txt  this file
  LICENSE-CC-BY-SA-4.0.txt      Creative Commons Attribution-ShareAlike 4.0 legal code

Stable links to the newest version: https://shiberu.app/data/frequency/th-frequency-latest.tsv
and https://shiberu.app/data/frequency/th-frequency-latest.tsv.gz

Columns
-------

  rank         1 = most frequent
  lemma        the word as written
  per_million  blended occurrences per million word tokens

How it was made
---------------

Sources (share of the blend):

  - FineWeb-2 (tha_Thai) (web pages, 17.5%): ODC-By 1.0; Common Crawl terms of use. https://huggingface.co/datasets/HuggingFaceFW/fineweb-2
  - HPLT 2.0 (tha_Thai) (web pages, 17.5%): CC0 1.0 (packaging); the texts belong to their authors. https://huggingface.co/datasets/HPLT/HPLT2.0_cleaned
  - Forums and reviews (FineWeb-2, HPLT 2.0), Wisesight sentiment corpus, Wongnai reviews (online comments, 30%): ODC-By 1.0; CC0 1.0 (HPLT packaging); CC0 1.0; LGPL-3.0. https://github.com/PyThaiNLP/wisesight-sentiment
  - OpenSubtitles v2024 (OPUS) (film and TV subtitles, 15%): OPUS: credit opensubtitles.org and cite Lison & Tiedemann 2016. https://opus.nlpl.eu/OpenSubtitles/corpus/version/OpenSubtitles
  - YODAS YouTube captions (th000) (transcribed speech and video captions, 5%): CC BY 3.0. https://huggingface.co/datasets/espnet/yodas
  - Thai Wikipedia (encyclopedia, 15%): CC BY-SA 4.0. https://th.wikipedia.org/

Thai has no spaces between words, so every text was cut into words by
Shiberu's Thai segmenter (PyThaiNLP newmm, exactly as the Shiberu Reader
cuts it), and each key is a word as the Reader shows it:
ขอบคุณครับ -> ขอบคุณ + ครับ, ฉันอยากกินข้าว -> ฉัน + อยาก + กินข้าว.
Thai does not inflect, so a key is the word as written.

Each corpus gives a per-million rate for every word. The blend is a
weighted median: a word's score is the highest rate that corpora holding
at least half of the weight reach, so the written side (web + Wikipedia)
or the informal side (forums, social posts and reviews + subtitles +
captions) can carry a word, but no single corpus can lift its own
oddities. A word must occur in at least two corpora and at least 3
times. A host holds at most 1.5% of a web corpus (forums 10%) and a line
repeated across pages is read once. per_million is the blended rate.

Kept: spaced dictionary entries (ต่าง ๆ), interjections, laughter in
letters (ฮ่า, อิอิ), names. Left out: keys with Latin letters or digits,
555 and ถถถ, typing slips (ค่ะะะ, เเ), lone letters but ณ, pieces cut
off unknown names or mis-cut phrases, and casino, adult, Wikimedia,
dictionary and translator sites.

Only counts are published: no text from any source is in these files.

Licence
-------

CC BY-SA 4.0 (https://creativecommons.org/licenses/by-sa/4.0/); the legal code is in LICENSE-CC-BY-SA-4.0.txt.
You may copy, share and adapt the list for any purpose, including
commercially, as long as you give credit and share what you adapt from
it (for example a list built from this one) under the same licence.
Please credit it as:

  Shiberu Thai Word Frequency List 2026 by Shiberu (https://shiberu.app/thai-frequency-list), licensed under CC BY-SA 4.0.

Source credits (please keep them with redistributed copies):

  - Contains information from FineWeb-2 (Hugging Face), made available under the Open Data Commons Attribution License (ODC-By) v1.0, built from Common Crawl.
  - HPLT 2.0 cleaned web data (High Performance Language Technologies project), packaging released under CC0 1.0, built from the Internet Archive and Common Crawl.
  - The forum and review pages of FineWeb-2 and HPLT 2.0 (see above).
  - Wisesight Sentiment Corpus by Wisesight (Thailand) Co., Ltd. and PyThaiNLP (https://github.com/PyThaiNLP/wisesight-sentiment), CC0 1.0.
  - Wongnai Corpus restaurant reviews by Wongnai Media Co., Ltd. (https://github.com/wongnai/wongnai-corpus), LGPL-3.0.
  - OpenSubtitles v2024 from OPUS (http://www.opensubtitles.org/; P. Lison and J. Tiedemann, 2016, "OpenSubtitles2016: Extracting Large Parallel Corpora from Movie and TV Subtitles", LREC 2016).
  - YODAS (ESPnet; X. Li et al., 2023, "YODAS: Youtube-Oriented Dataset for Audio and Speech"), the uploaders' own Thai captions (th000) of Creative Commons videos, CC BY 3.0.
  - Thai Wikipedia (Wikimedia dump 20231101.th), CC BY-SA 4.0.

The sources are credited as their licences and terms ask. The list holds
statistics about the texts (which words occur and how often), not the texts.

Questions and corrections: support@shiberu.app
