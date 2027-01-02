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
  type: 'info',
  title: 'Bolla is in beta',
  body: "We're still working on Bolla, so things can change or stop working. We can't promise that data on our server stays, including friend connections. Tell us about bugs and ideas on Discord. The link is in Settings under About.",
  expires: '2027-02-01T00:00:00Z',
};
