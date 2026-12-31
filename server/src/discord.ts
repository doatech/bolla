import { HttpError } from './validate.ts';

// The same as in DiscordSignIn.cs of the plugin.
const CLIENT_ID = '1586015724369871130';
const TIMEOUT_MS = 8000; // the plugin waits 10 seconds for the whole call

export type Discord = ReturnType<typeof createDiscord>;

// The one thing this server asks Discord: whose account it is. The access is a player's, sent along by their plugin. It is not kept, and
// neither it nor what Discord answers may get into the log.
export function createDiscord(url: string) {
  async function ask(access: string, notRefused: () => void) {
    let status = 0; // while Discord has not answered
    try {
      const response = await fetch(`${url}/api/v10/oauth2/@me`, {
        headers: { authorization: `Bearer ${access}`, 'user-agent': 'DiscordBot (https://bolla.dev, 1)' },
        redirect: 'error',
        signal: AbortSignal.timeout(TIMEOUT_MS),
      });
      status = response.status;
      if (response.ok) return await response.json();
      await response.body?.cancel();
      if (status === 401) return null;
    } catch {
      // Below, as for every other answer.
    } finally {
      // Only these count at Discord against the address that asks.
      if (![401, 403, 429].includes(status)) notRefused();
    }
    throw new HttpError(503, "Discord can't be reached, try again later", 'discordDown');
  }

  return {
    // Returns the ID of the account. notRefused is called unless Discord refused the request.
    async accountOf(access: string, notRefused: () => void): Promise<string> {
      const answer = await ask(access, notRefused);
      // Also of what application the access is for: with one that a player gave to another application, whoever runs that could come here as them.
      if (answer?.application?.id !== CLIENT_ID || !/^\d{15,20}$/.test(answer.user?.id ?? ''))
        throw new HttpError(403, "Discord didn't confirm your account, connect again", 'discord');
      return answer.user.id;
    },
  };
}
