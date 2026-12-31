// What every connected player sees in a banner at the bottom of the Bolla window, until they close it. To say something new, change it here:
// it is live a few minutes after the merge, without a release, so change only MESSAGE. The rest has to fit the server that is running.
// Whoever closed the one before sees the new one. null: no message.
//
// type     'info': news, in the colours of the window. 'warning': something players should know before it happens, in amber.
//          'problem': something doesn't work right now, in red.
// title    Up to 60 characters, and enough on its own.
// body     Up to 240 characters. It can be empty. Both are plain text, without links.
// expires  When it goes away by itself, in UTC.
export const TYPES = ['info', 'warning', 'problem'] as const;
export type Message = { type: (typeof TYPES)[number]; title: string; body: string; expires: string };

export const MESSAGE: Message | null = {
  type: 'warning',
  title: 'Server security updates on Sat 2 January',
  body: 'Bolla will go offline once between 01:00 and 03:00 Server Time, for about 5 minutes, up to 10. Please update before then, as versions before 0.2.113 can stay offline until you restart it. Thanks.',
  expires: '2027-01-02T03:00:00Z',
};
