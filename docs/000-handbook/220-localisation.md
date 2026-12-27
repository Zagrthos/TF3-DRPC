---
title: Localisation rules
type: rules
summary: The source language, keys and placeholders of a translated product, when a text is translated, how code and services hand over text, and how much room a translation needs.
audience: [agent, human]
last_reviewed: 2026-12-26
status: current
---

# Localisation rules

These rules apply to each text that the product shows in more than one language.
Which languages it has, where their files are and how it chooses one is in a page of the project.

## Languages and keys

1. **British English is the source and the fallback, unless a page of the project names another language,** for example because its users and the people who write its texts speak that one.
   Every other language is translated from the source, so that no mistake of one translation reaches the next.
   American English differs from British English only in its spelling.
2. **A key says what the text is,** such as `privacy.scope`, and never its position or a number, so that new or moved text changes no other key.
   It is an identifier and [keeps its spelling](050-writing-style.md#language).
3. **A new key goes into every language in the same pull request,** because a gap shows only to the people who read that language.
   Where the text still changes often, a page of the project can name a later time for the other languages, and a check then lists what each of them lacks.
4. **A changed text is translated again in the same pull request,** because the old translation would go on saying what is no longer true.
   Where an empty value falls back to the source, a text that cannot be translated yet is emptied.
5. **A translation keeps the tone, the form of address and the terms that the product already uses in that language,** such as "du" or "Sie" in German and the name of a setting, because a mixture reads like two products and a user does not find a setting under a second name.
6. **A text that is the same in every language is marked where the format allows it,** such as the name of a product, and has the value of the source in each of them.
7. **Two places share a key only when the text has the same meaning and the same role in both,** because another language can need two words where English has one.
8. **Every text of the source language has a comment for the translator,** which says where the text stands and what each placeholder is, because a translator sees a word without its screen.
   A text that is marked as the same in every language needs none, because nobody translates it.

## Placeholders and sentences

1. **A translation has the same placeholders as the source,** written in the same way.
   Their order may change, because a missing or changed one shows a gap or ends in an error.
2. **A sentence is one text and is never put together from translated parts,** because each language has its own order of words.
   A link or bold text inside it is a placeholder that the interface fills.
3. **A date or a number that a person reads is formatted for the region of the user and not for the language of the interface,** because somebody can read English and write dates in another way.
   A website is an exception and uses the language of the page, because a browser tells it a list of languages and not reliably the region.
   An engine whose runtime does not report that region reliably is another one, and the page of the engine says what counts there.
   No such text is put together by hand.
4. **No text depends on the number beside it,** because languages have different plural forms.
   It is phrased as "Lines skipped: {0}", or has a key for each form that the language needs.

## Text in code

1. **No text of the interface stands in the code or the markup.**
   It comes from the files of the translations, so a translator finds all of it.
2. **A service hands over an identifier with its arguments and no finished text,** such as an error code, and the interface turns it into a sentence.
   The service then needs no language, and a test can compare the identifier.
   An exception whose message a user can see is different: it carries the translated message beside its code, because nothing translates it later.
   A message that only reports a mistake in the program stays in English.
3. **An error is recognised by its type or its code and never by its message,** because the message can be in another language.

## Room for the text

1. **A control has room for the longest translation,** which is often twice as long as the English text, and more for a single word.
   A label that can still be too long wraps or ends in an ellipsis, and the full text stays reachable.
2. **After a change of a layout, look at it in the languages with the longest labels,** such as German and Russian, because no build shows a text that is cut off.
3. **The text also has room when the user has chosen larger letters** in the settings of the system, so no control with a text has a fixed height.
4. **A new language is tried with the font of the product first,** because a missing letter shows as an empty box.

## Checks

**A test compares the files of the languages:** the same keys, the same placeholders, and no empty text in the source.
A person sees such a gap only in the language that has it.
