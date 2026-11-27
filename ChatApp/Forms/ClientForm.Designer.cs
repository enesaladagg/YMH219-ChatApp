using YMH219.ChatApp.Controls;

namespace YMH219.ChatApp.Forms;

partial class ClientForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        toolTip = new ToolTip(components);
        typingTimer = new System.Windows.Forms.Timer(components);
        loginPanel = new Panel();
        loginCard = new Panel();
        loginTitle = new Label();
        loginHint = new Label();
        nameLabel = new Label();
        namePanel = new RoundedPanel();
        nameBox = new TextBox();
        hostLabel = new Label();
        hostPanel = new RoundedPanel();
        hostBox = new TextBox();
        portLabel = new Label();
        portPanel = new RoundedPanel();
        portBox = new TextBox();
        connectButton = new ModernButton();
        loginStatus = new Label();
        mainPanel = new Panel();
        sidePanel = new Panel();
        conversationList = new ConversationList();
        searchHolder = new Panel();
        searchPanel = new RoundedPanel();
        searchBox = new TextBox();
        mePanel = new Panel();
        meAvatar = new Panel();
        meName = new Label();
        meAbout = new Label();
        newGroupButton = new ModernButton();
        themeButton = new ModernButton();
        sideBottomPanel = new Panel();
        disconnectButton = new ModernButton();
        chatPanel = new Panel();
        chatView = new ChatView();
        searchChatPanel = new Panel();
        searchChatBox = new TextBox();
        bannerPanel = new Panel();
        bannerLabel = new Label();
        reconnectButton = new ModernButton();
        headerPanel = new Panel();
        headerAvatar = new Panel();
        headerTitle = new Label();
        headerSubtitle = new Label();
        headerButtons = new FlowLayoutPanel();
        exportButton = new ModernButton();
        searchChatButton = new ModernButton();
        leaveGroupButton = new ModernButton();
        addMemberButton = new ModernButton();
        replyPanel = new Panel();
        replyLabel = new Label();
        cancelReplyButton = new ModernButton();
        composerPanel = new Panel();
        emojiButton = new ModernButton();
        attachButton = new ModernButton();
        messagePanel = new RoundedPanel();
        messageBox = new TextBox();
        cameraButton = new ModernButton();
        sendButton = new ModernButton();
        recordPanel = new Panel();
        recordLabel = new Label();
        cancelRecordButton = new ModernButton();
        sendRecordButton = new ModernButton();
        loginPanel.SuspendLayout();
        loginCard.SuspendLayout();
        namePanel.SuspendLayout();
        hostPanel.SuspendLayout();
        portPanel.SuspendLayout();
        mainPanel.SuspendLayout();
        sidePanel.SuspendLayout();
        searchHolder.SuspendLayout();
        searchPanel.SuspendLayout();
        mePanel.SuspendLayout();
        sideBottomPanel.SuspendLayout();
        chatPanel.SuspendLayout();
        searchChatPanel.SuspendLayout();
        bannerPanel.SuspendLayout();
        headerPanel.SuspendLayout();
        headerButtons.SuspendLayout();
        replyPanel.SuspendLayout();
        composerPanel.SuspendLayout();
        messagePanel.SuspendLayout();
        recordPanel.SuspendLayout();
        SuspendLayout();
        //
        // typingTimer
        //
        typingTimer.Enabled = true;
        typingTimer.Interval = 250;
        typingTimer.Tick += TypingTimer_Tick;
        //
        // loginPanel
        //
        loginPanel.Controls.Add(loginCard);
        loginPanel.Dock = DockStyle.Fill;
        loginPanel.Name = "loginPanel";
        //
        // loginCard
        //
        loginCard.Controls.Add(loginTitle);
        loginCard.Controls.Add(loginHint);
        loginCard.Controls.Add(nameLabel);
        loginCard.Controls.Add(namePanel);
        loginCard.Controls.Add(hostLabel);
        loginCard.Controls.Add(hostPanel);
        loginCard.Controls.Add(portLabel);
        loginCard.Controls.Add(portPanel);
        loginCard.Controls.Add(connectButton);
        loginCard.Controls.Add(loginStatus);
        loginCard.Location = new Point(280, 100);
        loginCard.Name = "loginCard";
        loginCard.Size = new Size(380, 420);
        loginCard.Tag = "surface";
        //
        // loginTitle
        //
        loginTitle.Font = new Font("Segoe UI Semibold", 18F);
        loginTitle.Location = new Point(30, 24);
        loginTitle.Name = "loginTitle";
        loginTitle.Size = new Size(320, 40);
        loginTitle.Text = "💬 YMH219 Chat";
        loginTitle.TextAlign = ContentAlignment.MiddleCenter;
        //
        // loginHint
        //
        loginHint.Location = new Point(30, 66);
        loginHint.Name = "loginHint";
        loginHint.Size = new Size(320, 22);
        loginHint.Tag = "muted";
        loginHint.Text = "Adınızı yazın ve sunucuya bağlanın";
        loginHint.TextAlign = ContentAlignment.MiddleCenter;
        //
        // nameLabel
        //
        nameLabel.Font = new Font("Segoe UI", 8F);
        nameLabel.Location = new Point(40, 102);
        nameLabel.Name = "nameLabel";
        nameLabel.Size = new Size(200, 18);
        nameLabel.Tag = "muted";
        nameLabel.Text = "KULLANICI ADI";
        //
        // namePanel
        //
        namePanel.Controls.Add(nameBox);
        namePanel.Location = new Point(40, 122);
        namePanel.Name = "namePanel";
        namePanel.Padding = new Padding(10, 8, 10, 0);
        namePanel.Size = new Size(300, 36);
        namePanel.TabIndex = 0;
        //
        // nameBox
        //
        nameBox.BorderStyle = BorderStyle.None;
        nameBox.Dock = DockStyle.Fill;
        nameBox.MaxLength = 20;
        nameBox.Name = "nameBox";
        //
        // hostLabel
        //
        hostLabel.Font = new Font("Segoe UI", 8F);
        hostLabel.Location = new Point(40, 172);
        hostLabel.Name = "hostLabel";
        hostLabel.Size = new Size(200, 18);
        hostLabel.Tag = "muted";
        hostLabel.Text = "SUNUCU ADRESİ";
        //
        // hostPanel
        //
        hostPanel.Controls.Add(hostBox);
        hostPanel.Location = new Point(40, 192);
        hostPanel.Name = "hostPanel";
        hostPanel.Padding = new Padding(10, 8, 10, 0);
        hostPanel.Size = new Size(206, 36);
        hostPanel.TabIndex = 1;
        //
        // hostBox
        //
        hostBox.BorderStyle = BorderStyle.None;
        hostBox.Dock = DockStyle.Fill;
        hostBox.Name = "hostBox";
        hostBox.Text = "127.0.0.1";
        //
        // portLabel
        //
        portLabel.Font = new Font("Segoe UI", 8F);
        portLabel.Location = new Point(258, 172);
        portLabel.Name = "portLabel";
        portLabel.Size = new Size(80, 18);
        portLabel.Tag = "muted";
        portLabel.Text = "PORT";
        //
        // portPanel
        //
        portPanel.Controls.Add(portBox);
        portPanel.Location = new Point(258, 192);
        portPanel.Name = "portPanel";
        portPanel.Padding = new Padding(10, 8, 10, 0);
        portPanel.Size = new Size(82, 36);
        portPanel.TabIndex = 2;
        //
        // portBox
        //
        portBox.BorderStyle = BorderStyle.None;
        portBox.Dock = DockStyle.Fill;
        portBox.MaxLength = 5;
        portBox.Name = "portBox";
        //
        // connectButton
        //
        connectButton.Font = new Font("Segoe UI Semibold", 11F);
        connectButton.Location = new Point(40, 252);
        connectButton.Name = "connectButton";
        connectButton.Size = new Size(300, 44);
        connectButton.TabIndex = 3;
        connectButton.Text = "Bağlan";
        connectButton.Icon = "\uE71B";
        connectButton.Click += ConnectButton_Click;
        //
        // loginStatus
        //
        loginStatus.Location = new Point(30, 310);
        loginStatus.Name = "loginStatus";
        loginStatus.Size = new Size(320, 90);
        loginStatus.Tag = "muted";
        loginStatus.TextAlign = ContentAlignment.TopCenter;
        loginStatus.UseMnemonic = false;
        //
        // mainPanel
        //
        mainPanel.Controls.Add(chatPanel);
        mainPanel.Controls.Add(sidePanel);
        mainPanel.Dock = DockStyle.Fill;
        mainPanel.Name = "mainPanel";
        mainPanel.Visible = false;
        //
        // sidePanel
        //
        sidePanel.Controls.Add(conversationList);
        sidePanel.Controls.Add(searchHolder);
        sidePanel.Controls.Add(mePanel);
        sidePanel.Controls.Add(sideBottomPanel);
        sidePanel.Dock = DockStyle.Left;
        sidePanel.Name = "sidePanel";
        sidePanel.Size = new Size(300, 640);
        sidePanel.Tag = "surface";
        //
        // conversationList
        //
        conversationList.Dock = DockStyle.Fill;
        conversationList.Name = "conversationList";
        conversationList.Tag = "surface";
        //
        // searchHolder
        //
        searchHolder.Controls.Add(searchPanel);
        searchHolder.Dock = DockStyle.Top;
        searchHolder.Name = "searchHolder";
        searchHolder.Padding = new Padding(12, 4, 12, 8);
        searchHolder.Size = new Size(300, 46);
        //
        // searchPanel
        //
        searchPanel.Controls.Add(searchBox);
        searchPanel.Dock = DockStyle.Fill;
        searchPanel.Name = "searchPanel";
        searchPanel.Padding = new Padding(12, 8, 12, 0);
        //
        // searchBox
        //
        searchBox.BorderStyle = BorderStyle.None;
        searchBox.Dock = DockStyle.Fill;
        searchBox.Name = "searchBox";
        searchBox.PlaceholderText = "🔍 Sohbet veya kişi ara";
        searchBox.TextChanged += SearchBox_TextChanged;
        //
        // mePanel
        //
        mePanel.Controls.Add(meAvatar);
        mePanel.Controls.Add(meName);
        mePanel.Controls.Add(meAbout);
        mePanel.Controls.Add(newGroupButton);
        mePanel.Controls.Add(themeButton);
        mePanel.Dock = DockStyle.Top;
        mePanel.Name = "mePanel";
        mePanel.Size = new Size(300, 64);
        //
        // meAvatar
        //
        meAvatar.Cursor = Cursors.Hand;
        meAvatar.Location = new Point(12, 12);
        meAvatar.Name = "meAvatar";
        meAvatar.Size = new Size(40, 40);
        meAvatar.Click += ProfileArea_Click;
        //
        // meName
        //
        meName.AutoEllipsis = true;
        meName.Font = new Font("Segoe UI Semibold", 11F);
        meName.Location = new Point(60, 11);
        meName.Name = "meName";
        meName.Size = new Size(146, 22);
        meName.UseMnemonic = false;
        //
        // meAbout
        //
        meAbout.AutoEllipsis = true;
        meAbout.Cursor = Cursors.Hand;
        meAbout.Font = new Font("Segoe UI", 8.5F);
        meAbout.Location = new Point(60, 33);
        meAbout.Name = "meAbout";
        meAbout.Size = new Size(146, 20);
        meAbout.Tag = "muted";
        meAbout.UseMnemonic = false;
        meAbout.Click += ProfileArea_Click;
        //
        // newGroupButton
        //
        newGroupButton.Location = new Point(210, 14);
        newGroupButton.Name = "newGroupButton";
        newGroupButton.Size = new Size(40, 36);
        newGroupButton.Text = "";
        newGroupButton.Icon = "\uE716";
        toolTip.SetToolTip(newGroupButton, "Yeni grup");
        newGroupButton.Variant = ButtonVariant.Ghost;
        newGroupButton.Click += NewGroupButton_Click;
        //
        // themeButton
        //
        themeButton.Location = new Point(252, 14);
        themeButton.Name = "themeButton";
        themeButton.Size = new Size(40, 36);
        themeButton.Text = "";
        themeButton.Icon = "\uE790";
        toolTip.SetToolTip(themeButton, "Görünüm: tema, renk ve arka plan");
        themeButton.Variant = ButtonVariant.Ghost;
        themeButton.Click += ThemeButton_Click;
        //
        // sideBottomPanel
        //
        sideBottomPanel.Controls.Add(disconnectButton);
        sideBottomPanel.Dock = DockStyle.Bottom;
        sideBottomPanel.Name = "sideBottomPanel";
        sideBottomPanel.Padding = new Padding(12, 8, 12, 12);
        sideBottomPanel.Size = new Size(300, 56);
        //
        // disconnectButton
        //
        disconnectButton.Dock = DockStyle.Fill;
        disconnectButton.Name = "disconnectButton";
        disconnectButton.Text = "Bağlantıyı Kes";
        disconnectButton.Icon = "\uE7E8";
        disconnectButton.Variant = ButtonVariant.Secondary;
        disconnectButton.Click += DisconnectButton_Click;
        //
        // chatPanel
        //
        chatPanel.Controls.Add(chatView);
        chatPanel.Controls.Add(searchChatPanel);
        chatPanel.Controls.Add(bannerPanel);
        chatPanel.Controls.Add(headerPanel);
        chatPanel.Controls.Add(replyPanel);
        chatPanel.Controls.Add(composerPanel);
        chatPanel.Controls.Add(recordPanel);
        chatPanel.Dock = DockStyle.Fill;
        chatPanel.Name = "chatPanel";
        //
        // chatView
        //
        chatView.AllowDrop = true;
        chatView.Dock = DockStyle.Fill;
        chatView.Name = "chatView";
        chatView.DragDrop += ChatView_DragDrop;
        chatView.DragEnter += ChatView_DragEnter;
        //
        // searchChatPanel
        //
        searchChatPanel.Controls.Add(searchChatBox);
        searchChatPanel.Dock = DockStyle.Top;
        searchChatPanel.Name = "searchChatPanel";
        searchChatPanel.Padding = new Padding(16, 8, 16, 6);
        searchChatPanel.Size = new Size(640, 38);
        searchChatPanel.Tag = "card";
        searchChatPanel.Visible = false;
        //
        // searchChatBox
        //
        searchChatBox.BorderStyle = BorderStyle.None;
        searchChatBox.Dock = DockStyle.Fill;
        searchChatBox.Name = "searchChatBox";
        searchChatBox.PlaceholderText = "Bu sohbette ara…";
        searchChatBox.TextChanged += SearchChatBox_TextChanged;
        //
        // bannerPanel
        //
        bannerPanel.Controls.Add(bannerLabel);
        bannerPanel.Controls.Add(reconnectButton);
        bannerPanel.Dock = DockStyle.Top;
        bannerPanel.Name = "bannerPanel";
        bannerPanel.Padding = new Padding(16, 5, 12, 5);
        bannerPanel.Size = new Size(640, 42);
        bannerPanel.Tag = "card";
        bannerPanel.Visible = false;
        //
        // bannerLabel
        //
        bannerLabel.AutoEllipsis = true;
        bannerLabel.Dock = DockStyle.Fill;
        bannerLabel.Name = "bannerLabel";
        bannerLabel.TextAlign = ContentAlignment.MiddleLeft;
        bannerLabel.UseMnemonic = false;
        //
        // reconnectButton
        //
        reconnectButton.Dock = DockStyle.Right;
        reconnectButton.Name = "reconnectButton";
        reconnectButton.Size = new Size(130, 32);
        reconnectButton.Text = "Bağlan";
        reconnectButton.Icon = "\uE71B";
        reconnectButton.Click += ReconnectButton_Click;
        //
        // headerPanel
        //
        headerPanel.Controls.Add(headerAvatar);
        headerPanel.Controls.Add(headerTitle);
        headerPanel.Controls.Add(headerSubtitle);
        headerPanel.Controls.Add(headerButtons);
        headerPanel.Dock = DockStyle.Top;
        headerPanel.Name = "headerPanel";
        headerPanel.Size = new Size(640, 64);
        headerPanel.Tag = "surface";
        //
        // headerAvatar
        //
        headerAvatar.Location = new Point(16, 12);
        headerAvatar.Name = "headerAvatar";
        headerAvatar.Size = new Size(40, 40);
        //
        // headerTitle
        //
        headerTitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        headerTitle.AutoEllipsis = true;
        headerTitle.Font = new Font("Segoe UI Semibold", 11.5F);
        headerTitle.Location = new Point(66, 10);
        headerTitle.Name = "headerTitle";
        headerTitle.Size = new Size(390, 24);
        headerTitle.UseMnemonic = false;
        //
        // headerSubtitle
        //
        headerSubtitle.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        headerSubtitle.AutoEllipsis = true;
        headerSubtitle.Font = new Font("Segoe UI", 8.5F);
        headerSubtitle.Location = new Point(66, 35);
        headerSubtitle.Name = "headerSubtitle";
        headerSubtitle.Size = new Size(390, 20);
        headerSubtitle.UseMnemonic = false;
        //
        // headerButtons
        //
        headerButtons.Controls.Add(exportButton);
        headerButtons.Controls.Add(searchChatButton);
        headerButtons.Controls.Add(leaveGroupButton);
        headerButtons.Controls.Add(addMemberButton);
        headerButtons.Dock = DockStyle.Right;
        headerButtons.FlowDirection = FlowDirection.RightToLeft;
        headerButtons.Name = "headerButtons";
        headerButtons.Padding = new Padding(0, 11, 8, 0);
        headerButtons.AutoSize = true;
        headerButtons.Size = new Size(240, 64);
        headerButtons.WrapContents = false;
        //
        // exportButton
        //
        exportButton.Margin = new Padding(1);
        exportButton.Name = "exportButton";
        exportButton.Size = new Size(120, 38);
        exportButton.Text = "Dışa aktar";
        exportButton.Icon = "\uE896";
        toolTip.SetToolTip(exportButton, "Geçmişi dışa aktar");
        exportButton.Variant = ButtonVariant.Ghost;
        exportButton.Click += ExportButton_Click;
        //
        // searchChatButton
        //
        searchChatButton.Margin = new Padding(1);
        searchChatButton.Name = "searchChatButton";
        searchChatButton.Size = new Size(38, 38);
        searchChatButton.Text = "";
        searchChatButton.Icon = "\uE721";
        toolTip.SetToolTip(searchChatButton, "Sohbette ara");
        searchChatButton.Variant = ButtonVariant.Ghost;
        searchChatButton.Click += SearchChatButton_Click;
        //
        // leaveGroupButton
        //
        leaveGroupButton.Margin = new Padding(1);
        leaveGroupButton.Name = "leaveGroupButton";
        leaveGroupButton.Size = new Size(38, 38);
        leaveGroupButton.Text = "";
        leaveGroupButton.Icon = "\uF3B1";
        toolTip.SetToolTip(leaveGroupButton, "Gruptan ayrıl");
        leaveGroupButton.Variant = ButtonVariant.Ghost;
        leaveGroupButton.Visible = false;
        leaveGroupButton.Click += LeaveGroupButton_Click;
        //
        // addMemberButton
        //
        addMemberButton.Margin = new Padding(1);
        addMemberButton.Name = "addMemberButton";
        addMemberButton.Size = new Size(38, 38);
        addMemberButton.Text = "";
        addMemberButton.Icon = "\uE8FA";
        toolTip.SetToolTip(addMemberButton, "Gruba üye ekle");
        addMemberButton.Variant = ButtonVariant.Ghost;
        addMemberButton.Visible = false;
        addMemberButton.Click += AddMemberButton_Click;
        //
        // replyPanel
        //
        replyPanel.Controls.Add(replyLabel);
        replyPanel.Controls.Add(cancelReplyButton);
        replyPanel.Dock = DockStyle.Bottom;
        replyPanel.Name = "replyPanel";
        replyPanel.Padding = new Padding(16, 4, 12, 4);
        replyPanel.Size = new Size(640, 38);
        replyPanel.Tag = "card";
        replyPanel.Visible = false;
        //
        // replyLabel
        //
        replyLabel.AutoEllipsis = true;
        replyLabel.Dock = DockStyle.Fill;
        replyLabel.Name = "replyLabel";
        replyLabel.TextAlign = ContentAlignment.MiddleLeft;
        replyLabel.UseMnemonic = false;
        //
        // cancelReplyButton
        //
        cancelReplyButton.Dock = DockStyle.Right;
        cancelReplyButton.Name = "cancelReplyButton";
        cancelReplyButton.Size = new Size(34, 30);
        cancelReplyButton.Text = "";
        cancelReplyButton.Icon = "\uE711";
        cancelReplyButton.Variant = ButtonVariant.Ghost;
        cancelReplyButton.Click += CancelReplyButton_Click;
        //
        // composerPanel
        //
        composerPanel.Controls.Add(emojiButton);
        composerPanel.Controls.Add(attachButton);
        composerPanel.Controls.Add(messagePanel);
        composerPanel.Controls.Add(cameraButton);
        composerPanel.Controls.Add(sendButton);
        composerPanel.Dock = DockStyle.Bottom;
        composerPanel.Name = "composerPanel";
        composerPanel.Size = new Size(640, 62);
        composerPanel.Tag = "surface";
        //
        // emojiButton
        //
        emojiButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        emojiButton.IconSize = 15F;
        emojiButton.Location = new Point(8, 11);
        emojiButton.Name = "emojiButton";
        emojiButton.Size = new Size(40, 40);
        emojiButton.Text = "";
        emojiButton.Icon = "\uE76E";
        toolTip.SetToolTip(emojiButton, "Emoji ve sticker");
        emojiButton.Variant = ButtonVariant.Ghost;
        emojiButton.Click += EmojiButton_Click;
        //
        // attachButton
        //
        attachButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        attachButton.IconSize = 14F;
        attachButton.Location = new Point(50, 11);
        attachButton.Name = "attachButton";
        attachButton.Size = new Size(40, 40);
        attachButton.Text = "";
        attachButton.Icon = "\uE723";
        toolTip.SetToolTip(attachButton, "Fotoğraf, video veya dosya ekle");
        attachButton.Variant = ButtonVariant.Ghost;
        attachButton.Click += AttachButton_Click;
        //
        // messagePanel
        //
        messagePanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        messagePanel.Controls.Add(messageBox);
        messagePanel.Location = new Point(96, 11);
        messagePanel.Name = "messagePanel";
        messagePanel.Padding = new Padding(12, 10, 6, 6);
        messagePanel.Size = new Size(440, 40);
        messagePanel.TabIndex = 0;
        //
        // messageBox
        //
        messageBox.BorderStyle = BorderStyle.None;
        messageBox.Dock = DockStyle.Fill;
        messageBox.Multiline = true;
        messageBox.Name = "messageBox";
        messageBox.PlaceholderText = "Bir mesaj yazın";
        messageBox.KeyDown += MessageBox_KeyDown;
        messageBox.TextChanged += MessageBox_TextChanged;
        //
        // cameraButton
        //
        cameraButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        cameraButton.IconSize = 14F;
        cameraButton.Location = new Point(542, 11);
        cameraButton.Name = "cameraButton";
        cameraButton.Size = new Size(40, 40);
        cameraButton.Text = "";
        cameraButton.Icon = "\uE714";
        toolTip.SetToolTip(cameraButton, "Görüntülü mesaj kaydet");
        cameraButton.Variant = ButtonVariant.Ghost;
        cameraButton.Click += CameraButton_Click;
        //
        // sendButton
        //
        sendButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        sendButton.IconSize = 14F;
        sendButton.Location = new Point(588, 11);
        sendButton.Name = "sendButton";
        sendButton.Size = new Size(40, 40);
        sendButton.Text = "";
        sendButton.Icon = "\uE720";
        sendButton.Click += SendButton_Click;
        //
        // recordPanel
        //
        recordPanel.Controls.Add(recordLabel);
        recordPanel.Controls.Add(cancelRecordButton);
        recordPanel.Controls.Add(sendRecordButton);
        recordPanel.Dock = DockStyle.Bottom;
        recordPanel.Name = "recordPanel";
        recordPanel.Padding = new Padding(16, 11, 12, 11);
        recordPanel.Size = new Size(640, 62);
        recordPanel.Tag = "surface";
        recordPanel.Visible = false;
        //
        // recordLabel
        //
        recordLabel.Dock = DockStyle.Fill;
        recordLabel.Name = "recordLabel";
        recordLabel.TextAlign = ContentAlignment.MiddleLeft;
        //
        // cancelRecordButton
        //
        cancelRecordButton.Dock = DockStyle.Right;
        cancelRecordButton.Name = "cancelRecordButton";
        cancelRecordButton.Size = new Size(110, 40);
        cancelRecordButton.Text = "İptal";
        cancelRecordButton.Icon = "\uE74D";
        cancelRecordButton.Variant = ButtonVariant.Secondary;
        cancelRecordButton.Click += CancelRecordButton_Click;
        //
        // sendRecordButton
        //
        sendRecordButton.Dock = DockStyle.Right;
        sendRecordButton.Name = "sendRecordButton";
        sendRecordButton.Size = new Size(110, 40);
        sendRecordButton.Text = "Gönder";
        sendRecordButton.Icon = "\uE724";
        sendRecordButton.Click += SendRecordButton_Click;
        //
        // ClientForm
        //
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(940, 640);
        Controls.Add(mainPanel);
        Controls.Add(loginPanel);
        Font = new Font("Segoe UI", 9.75F);
        MinimumSize = new Size(760, 520);
        Name = "ClientForm";
        Text = "YMH219 Chat — İstemci";
        loginPanel.ResumeLayout(false);
        loginCard.ResumeLayout(false);
        namePanel.ResumeLayout(false);
        namePanel.PerformLayout();
        hostPanel.ResumeLayout(false);
        hostPanel.PerformLayout();
        portPanel.ResumeLayout(false);
        portPanel.PerformLayout();
        mainPanel.ResumeLayout(false);
        sidePanel.ResumeLayout(false);
        searchHolder.ResumeLayout(false);
        searchPanel.ResumeLayout(false);
        searchPanel.PerformLayout();
        mePanel.ResumeLayout(false);
        sideBottomPanel.ResumeLayout(false);
        chatPanel.ResumeLayout(false);
        searchChatPanel.ResumeLayout(false);
        searchChatPanel.PerformLayout();
        bannerPanel.ResumeLayout(false);
        headerPanel.ResumeLayout(false);
        headerButtons.ResumeLayout(false);
        replyPanel.ResumeLayout(false);
        composerPanel.ResumeLayout(false);
        messagePanel.ResumeLayout(false);
        messagePanel.PerformLayout();
        recordPanel.ResumeLayout(false);
        ResumeLayout(false);
    }

    #endregion

    private ToolTip toolTip;
    private System.Windows.Forms.Timer typingTimer;
    private Panel loginPanel;
    private Panel loginCard;
    private Label loginTitle;
    private Label loginHint;
    private Label nameLabel;
    private RoundedPanel namePanel;
    private TextBox nameBox;
    private Label hostLabel;
    private RoundedPanel hostPanel;
    private TextBox hostBox;
    private Label portLabel;
    private RoundedPanel portPanel;
    private TextBox portBox;
    private ModernButton connectButton;
    private Label loginStatus;
    private Panel mainPanel;
    private Panel sidePanel;
    private ConversationList conversationList;
    private Panel searchHolder;
    private RoundedPanel searchPanel;
    private TextBox searchBox;
    private Panel mePanel;
    private Panel meAvatar;
    private Label meName;
    private Label meAbout;
    private ModernButton newGroupButton;
    private ModernButton themeButton;
    private Panel sideBottomPanel;
    private ModernButton disconnectButton;
    private Panel chatPanel;
    private ChatView chatView;
    private Panel searchChatPanel;
    private TextBox searchChatBox;
    private Panel bannerPanel;
    private Label bannerLabel;
    private ModernButton reconnectButton;
    private Panel headerPanel;
    private Panel headerAvatar;
    private Label headerTitle;
    private Label headerSubtitle;
    private FlowLayoutPanel headerButtons;
    private ModernButton exportButton;
    private ModernButton searchChatButton;
    private ModernButton leaveGroupButton;
    private ModernButton addMemberButton;
    private Panel replyPanel;
    private Label replyLabel;
    private ModernButton cancelReplyButton;
    private Panel composerPanel;
    private ModernButton emojiButton;
    private ModernButton attachButton;
    private RoundedPanel messagePanel;
    private TextBox messageBox;
    private ModernButton cameraButton;
    private ModernButton sendButton;
    private Panel recordPanel;
    private Label recordLabel;
    private ModernButton cancelRecordButton;
    private ModernButton sendRecordButton;
}
