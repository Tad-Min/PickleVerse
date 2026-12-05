using System;
using System.Reflection;
using NUnit.Framework;
using PickleVerse.FrontEnd;
using UnityEngine;
using UnityEngine.TestTools;

namespace PickleVerse.Tests.FrontEnd
{
    public sealed class SocialLobbyConnectionTests
    {
        [TestCase("An unexpected error occurred invoking 'Whisper' on the server. HubException: Người chơi không còn ở sảnh. ",
            "Người chơi không còn ở sảnh")]
        [TestCase("Người chơi không còn ở sảnh.", "Người chơi không còn ở sảnh")]
        [TestCase("An unexpected error occurred invoking 'Whisper' on the server. HubException: Bạn cần ở sảnh để thì thầm.",
            "Bạn cần ở sảnh để thì thầm.")]
        [TestCase("An unexpected error occurred invoking 'Whisper' on the server.", "Không thực hiện được yêu cầu tới sảnh.")]
        public void InvocationFailureLogsServerErrorAndReturnsPlayerMessage(string serverError, string expected)
        {
            var connection = typeof(PlayerProgressionMenu).Assembly.GetType("PickleVerse.FrontEnd.SocialLobbyConnection", true);
            var failure = connection.GetMethod("InvocationFailure", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(failure, Is.Not.Null);

            LogAssert.Expect(LogType.Warning, serverError);
            var exception = (InvalidOperationException)failure.Invoke(null, new object[] { serverError });

            Assert.That(exception.Message, Is.EqualTo(expected));
        }
    }
}
