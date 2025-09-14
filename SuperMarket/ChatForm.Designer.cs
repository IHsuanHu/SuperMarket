namespace SuperMarket
{
    partial class ChatForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.sendButton = new System.Windows.Forms.Button();
            this.chatHistory = new System.Windows.Forms.RichTextBox();
            this.inputBox = new System.Windows.Forms.TextBox();
            this.SuspendLayout();
            // 
            // sendButton
            // 
            this.sendButton.Location = new System.Drawing.Point(316, 388);
            this.sendButton.Name = "sendButton";
            this.sendButton.Size = new System.Drawing.Size(113, 44);
            this.sendButton.TabIndex = 2;
            this.sendButton.Text = "Submit";
            this.sendButton.UseVisualStyleBackColor = true;
            
            // 
            // chatHistory
            // 
            this.chatHistory.Location = new System.Drawing.Point(0, -1);
            this.chatHistory.Name = "chatHistory";
            this.chatHistory.ReadOnly = true;
            this.chatHistory.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.chatHistory.Size = new System.Drawing.Size(800, 293);
            this.chatHistory.TabIndex = 3;
            this.chatHistory.Text = "";
            // 
            // inputBox
            // 
            this.inputBox.Location = new System.Drawing.Point(0, 312);
            this.inputBox.Name = "inputBox";
            this.inputBox.Size = new System.Drawing.Size(800, 22);
            this.inputBox.TabIndex = 1;
            // 
            // ChatForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.Beige;
            this.ClientSize = new System.Drawing.Size(800, 554);
            this.Controls.Add(this.chatHistory);
            this.Controls.Add(this.sendButton);
            this.Controls.Add(this.inputBox);
            this.Name = "ChatForm";
            this.Text = "Chat Support";
            this.Load += new System.EventHandler(this.ChatForm_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion
        private System.Windows.Forms.Button sendButton;
        private System.Windows.Forms.RichTextBox chatHistory;
        private System.Windows.Forms.TextBox inputBox;
    }
}