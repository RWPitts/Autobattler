using System;
using NUnit.Framework;

namespace Autobattler.Tests
{
    public class GameTextTableTests
    {
        [Test]
        public void ReadsPlainRows()
        {
            GameTextTable table = GameTextTable.Parse("key,en\nspeed.1x,1x\nunit.tank,Tank\n");

            Assert.AreEqual("1x", table.Get("speed.1x", "en"));
            Assert.AreEqual("Tank", table.Get("unit.tank", "en"));
        }

        [Test]
        public void QuotedFieldsKeepCommasQuotesAndNewlines()
        {
            GameTextTable table = GameTextTable.Parse("key,en\nhello,\"Hi, there\"\nquote,\"She said \"\"go\"\"\"\nlines,\"one\ntwo\"\n");

            Assert.AreEqual("Hi, there", table.Get("hello", "en"));
            Assert.AreEqual("She said \"go\"", table.Get("quote", "en"));
            Assert.AreEqual("one\ntwo", table.Get("lines", "en"));
        }

        [Test]
        public void CrLfAndLfLineEndingsParseTheSame()
        {
            GameTextTable crlf = GameTextTable.Parse("key,en\r\na,One\r\nb,Two\r\n");
            GameTextTable lf = GameTextTable.Parse("key,en\na,One\nb,Two\n");

            Assert.AreEqual(lf.Get("a", "en"), crlf.Get("a", "en"));
            Assert.AreEqual("Two", crlf.Get("b", "en"));
            Assert.AreEqual("Two", lf.Get("b", "en"));
        }

        [Test]
        public void CrLfInsideQuotesIsKept()
        {
            GameTextTable table = GameTextTable.Parse("key,en\r\nlines,\"one\r\ntwo\"\r\n");

            Assert.AreEqual("one\r\ntwo", table.Get("lines", "en"));
        }

        [Test]
        public void LastRowNeedsNoLineEnding()
        {
            GameTextTable table = GameTextTable.Parse("key,en\na,One");

            Assert.AreEqual("One", table.Get("a", "en"));
        }

        [Test]
        public void BlankLinesAreSkipped()
        {
            GameTextTable table = GameTextTable.Parse("key,en\n\na,One\r\n\r\nb,Two\n\n");

            Assert.AreEqual("One", table.Get("a", "en"));
            Assert.AreEqual("Two", table.Get("b", "en"));
        }

        [Test]
        public void ByteOrderMarkIsIgnored()
        {
            GameTextTable table = GameTextTable.Parse("﻿key,en\na,One\n");

            Assert.AreEqual("One", table.Get("a", "en"));
        }

        [Test]
        public void ReadsOneColumnPerLanguage()
        {
            GameTextTable table = GameTextTable.Parse("key,en,fr\nhello,Hello,Bonjour\n");

            CollectionAssert.AreEqual(new[] { "en", "fr" }, table.Languages);
            Assert.AreEqual("Bonjour", table.Get("hello", "fr"));
            Assert.AreEqual("Hello", table.Get("hello", "en"));
        }

        [Test]
        public void EmptyCellFallsBackToEnglish()
        {
            GameTextTable table = GameTextTable.Parse("key,en,fr\nhello,Hello,\nshort,Short\n");

            Assert.AreEqual("Hello", table.Get("hello", "fr"));
            Assert.AreEqual("Short", table.Get("short", "fr"));
        }

        [Test]
        public void UnknownLanguageFallsBackToEnglish()
        {
            GameTextTable table = GameTextTable.Parse("key,en\nhello,Hello\n");

            Assert.AreEqual("Hello", table.Get("hello", "de"));
        }

        [Test]
        public void UnknownKeyShowsAsHashKey()
        {
            GameTextTable table = GameTextTable.Parse("key,en\nhello,Hello\n");

            Assert.AreEqual("#no.such.key", table.Get("no.such.key", "en"));
        }

        [Test]
        public void KeyWithNoTextInAnyLanguageShowsAsHashKey()
        {
            GameTextTable table = GameTextTable.Parse("key,en,fr\nempty,,\n");

            Assert.AreEqual("#empty", table.Get("empty", "fr"));
        }

        [Test]
        public void LanguageNameRowGivesEachLanguagesOwnName()
        {
            GameTextTable table = GameTextTable.Parse("key,en,fr\nlanguage.name,English,Français\n");

            Assert.AreEqual("English", table.GetLanguageName("en"));
            Assert.AreEqual("Français", table.GetLanguageName("fr"));
        }

        [Test]
        public void EmptyTableShowsEveryKeyAsHashKey()
        {
            Assert.AreEqual("#a", GameTextTable.Empty().Get("a", "en"));
        }

        [Test]
        public void MissingHeaderThrows()
        {
            Assert.Throws<FormatException>(() => GameTextTable.Parse("a,One\n"));
            Assert.Throws<FormatException>(() => GameTextTable.Parse(string.Empty));
        }
    }
}
