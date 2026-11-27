namespace YMH219.ChatApp.Services;

/// <summary>Seçicideki emojiler. Listede olmayanlar Windows emoji paneli (Win + .) ile yazılabilir.</summary>
public static class EmojiCatalog
{
    public static readonly IReadOnlyList<(string Icon, IReadOnlyList<string> Items)> Categories =
    [
        ("😀", Split("😀 😃 😄 😁 😆 😅 🤣 😂 🙂 😉 😊 😇 🥰 😍 🤩 😘 😋 😜 🤪 🤗 🤭 🤫 🤔 🤐 😐 😏 😒 🙄 😬 😌 😴 🤒 🤯 🥳 😎 🤓 😕 🙁 😮 😳 🥺 😢 😭 😱 😤 😡 🤬 💀")),
        ("👍", Split("👍 👎 👌 🤌 ✌️ 🤞 🤟 🤘 🤙 👈 👉 👆 👇 ☝️ ✋ 🖐️ 👋 🤚 💪 🙏 👏 🙌 🤝 ✍️ 👀 🧠 🗣️ 👤 👥 🙋 🤷 🤦")),
        ("❤️", Split("❤️ 🧡 💛 💚 💙 💜 🖤 🤍 💔 💕 💞 💓 💗 💖 💘 💝 ✨ ⭐ 🌟 💫 🔥 💯 ✅ ❌ ❗ ❓ ⚠️ 💤 💬 🔔 🔒 🔑")),
        ("🐶", Split("🐶 🐱 🐭 🐹 🐰 🦊 🐻 🐼 🐨 🐯 🦁 🐮 🐷 🐸 🐵 🐔 🐧 🐦 🦆 🦅 🦉 🐺 🐴 🦄 🐝 🐛 🦋 🐢 🐍 🐙 🌸 🌳")),
        ("🍕", Split("🍎 🍌 🍉 🍇 🍓 🍒 🍑 🥝 🍅 🥑 🌽 🥕 🍞 🧀 🍳 🥓 🍔 🍟 🍕 🌭 🥪 🌮 🥗 🍝 🍜 🍣 🍰 🎂 🍫 🍿 ☕ 🍵")),
        ("⚽", Split("⚽ 🏀 🏐 🎾 🏓 🎮 🎲 🎯 🎸 🎧 🎤 🎬 📷 💻 📱 ⌨️ 🖥️ 💾 📚 📝 📅 📌 📎 💡 🚗 ✈️ 🚀 🏠 🏫 🎓 🎉 🎁"))
    ];

    public static readonly IReadOnlyList<string> Reactions = ["👍", "❤️", "😂", "😮", "😢", "🙏"];

    private static IReadOnlyList<string> Split(string items) => items.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
