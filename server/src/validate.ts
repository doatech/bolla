import { createHash } from 'node:crypto';
import type { IncomingMessage } from 'node:http';

export const ID = /^[0-9a-f]{32}$/;
// All the server is told of players who do not share: short enough to fit hundreds of characters.
const PREFIX = /^[0-9a-f]{4}$/;
// The same rule as CharacterName.IsValid in the plugin, which leaves out everyone whose name breaks it.
export const CHARACTER_NAME = /^(?=.{3,31}$)[A-Za-z'.-]+ [A-Za-z'.-]+$/;
// What ownerHash makes of a token. The plugin shows a player theirs, for the owner's give.
export const CLAIM_CODE = /^[0-9a-f]{64}$/;
const TOKEN = /^Bearer ([A-Za-z0-9_-]{32,128})$/;
// An access token of Discord's.
export const ACCESS = /^[A-Za-z0-9._-]{10,200}$/;
const MAX_PREFIXES = 256;
const MAX_HIDDEN_FROM = 30;
export const MAX_BLOCKS = 500;
const DEFAULT_COLOR = 0x5865f2;
const RESTRICTABLE = ['status', 'bio', 'tags', 'fc', 'links'] as const;
// Whom a player takes friend requests from.
const ASKERS = ['everyone', 'near', 'nobody'] as const;
const MAX_WORLDS = 2000;
const STATES = ['online', 'away', 'busy', 'party', 'rp', 'camera'] as const;
// The only picture addresses ever stored, so a profile cannot make its viewers' PCs talk to a server its owner controls.
const PICTURES = [
  /^https:\/\/cdn\.discordapp\.com\/(avatars|banners)\/\d{15,20}\/(a_)?[0-9a-f]{32}\.png$/,
  /^https:\/\/cdn\.discordapp\.com\/guilds\/\d{15,20}\/users\/\d{15,20}\/(avatars|banners)\/(a_)?[0-9a-f]{32}\.png$/,
  /^https:\/\/i\.postimg\.cc\/[A-Za-z0-9]{8}\/picture\.png$/,
];
const WORD = /^[a-z]{1,16}$/;
const HANDLE = /^[A-Za-z0-9_][A-Za-z0-9_.-]{0,63}$/;
// Discord alone lets a name start with a dot.
const DOTTED_HANDLE = /^\.[A-Za-z0-9_][A-Za-z0-9_.-]{0,62}$/;
// The same rule as WebAddress.IsCanonical in the plugin, which explains it.
const WEB_ADDRESS =
  /^https:\/\/(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+(?:[a-z]{2,63}|xn--[a-z0-9-]{1,59})(?:\/(?!(?:\.|%2[Ee]){1,2}(?:[/?#]|$))(?:[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)+(?:\?(?:[/?]|[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)?(?:#(?:[/?#]|[A-Za-z0-9._~!$&'()*+,;=:@[\]-]|%[0-9A-Fa-f]{2})*)?$/;
const MAX_WEB_ADDRESS = 200;

export type Link = {
  kind: string;
  handle?: string; // always there in what is stored; the address for kind 'other'
  name?: string;
  friendsOnly?: true;
  hiddenFrom?: string[];
  noButton?: true;
};

// Which part of a picture shows. zoom in percent, x and y in thousandths of the way from one end to the other.
export type Frame = { zoom: number; x: number; y: number };

export type Profile = {
  name: string;
  status: string;
  bio: string;
  tags: string[];
  color: number;
  icon: number;
  background?: number;
  backgroundEnd?: number;
  panel?: number;
  text?: number;
  bubble?: number;
  glow?: number;
  noBubbleStatus?: true;
  nameColor?: number;
  avatar?: string;
  banner?: string;
  avatarFrame?: Frame;
  bannerFrame?: Frame;
  pattern?: string;
  patternInBubbleColour?: true;
  patternColour?: number;
  shortBubble?: true;
  cropBottom?: true;
  fc?: { name: string; crest?: string };
  links?: Link[];
  friendsOnly?: (typeof RESTRICTABLE)[number][];
  audience?: 'friends';
};

export type Askers = (typeof ASKERS)[number];

export type PresenceOptions = { invisible: boolean; job: number; state: (typeof STATES)[number] };

// taken: the character is someone else's. discord: it has to be registered with Discord first. discordDown: that can't be checked now.
type Reason = 'taken' | 'discord' | 'discordDown';

export class HttpError extends Error {
  status: number;
  reason?: Reason;

  // reason: for a program to act on; the message is for the player.
  constructor(status: number, message: string, reason?: Reason) {
    super(message);
    this.status = status;
    this.reason = reason;
  }
}

function text(value: unknown, field: string, max: number, { min = 0, multiline = false } = {}) {
  if (typeof value !== 'string') throw new HttpError(400, `${field} must be text`);
  // JSON may carry escaped lone surrogates; .NET's System.Text.Json refuses them, and with them the whole reply.
  if (!value.isWellFormed()) throw new HttpError(400, `${field} is not valid text`);
  const s = (multiline ? value.replaceAll('\r\n', '\n') : value).trim();
  if (s.length < min || s.length > max) throw new HttpError(400, `${field} must be ${min}-${max} characters`);
  // biome-ignore lint/suspicious/noControlCharactersInRegex: they are what this looks for
  if (/[\u0000-\u001f\u007f]/.test(multiline ? s.replaceAll('\n', '') : s)) {
    throw new HttpError(400, `${field} contains control characters`);
  }
  return s;
}

export function int(value: unknown, field: string, max: number, min = 0) {
  if (typeof value !== 'number' || !Number.isInteger(value) || value < min || value > max)
    throw new HttpError(400, `${field} must be ${min}-${max}`);
  return value;
}

export function bool(value: unknown, field: string) {
  if (typeof value !== 'boolean') throw new HttpError(400, `${field} must be true or false`);
  return value;
}

function oneOf<T>(value: unknown, field: string, allowed: readonly T[]) {
  if (!allowed.includes(value as T)) throw new HttpError(400, `${field} must be one of ${allowed.join(', ')}`);
  return value as T;
}

export function match(value: unknown, field: string, ...patterns: RegExp[]) {
  if (typeof value !== 'string' || !patterns.some((p) => p.test(value))) throw new HttpError(400, `${field} is not valid`);
  return value;
}

export function object(value: unknown, field: string) {
  if (value === null || typeof value !== 'object' || Array.isArray(value)) throw new HttpError(400, `${field} must be an object`);
  return value as Record<string, unknown>;
}

function linkHandle(kind: unknown, value: unknown) {
  if (kind !== 'other') return match(value, 'link handle', HANDLE, ...(kind === 'discord' ? [DOTTED_HANDLE] : []));
  if (typeof value === 'string' && value.length > MAX_WEB_ADDRESS)
    throw new HttpError(400, `link handle must be at most ${MAX_WEB_ADDRESS} characters`);
  return match(value, 'link handle', WEB_ADDRESS);
}

// Its own name for a connection. Only 'other' needs one, since nothing else tells what it is.
function linkName(kind: unknown, value: unknown) {
  const name = text(value, 'link name', 32, { min: kind === 'other' ? 1 : 0 });
  return name !== '' && { name };
}

function hiddenFrom(value: unknown) {
  const idents = requireList(value, 'link hiddenFrom', 0, MAX_HIDDEN_FROM, ID, '32 hex characters');
  return idents.length > 0 && { hiddenFrom: idents };
}

function parseFrame(value: unknown, field: string): Frame {
  const { zoom, x, y } = object(value, field);
  return { zoom: int(zoom, `${field} zoom`, 300, 100), x: int(x, `${field} x`, 1000), y: int(y, `${field} y`, 1000) };
}

// Keeps only known fields, so what is stored and served is always well-formed. An optional one that is not set is left out.
export function parseProfile(body: unknown) {
  const input = object(body, 'profile');
  const tags = input.tags ?? [];
  if (!Array.isArray(tags) || tags.length > 8) throw new HttpError(400, 'tags must be a list of at most 8');
  const profile: Profile = {
    name: text(input.name ?? '', 'name', 32),
    status: text(input.status ?? '', 'status', 80),
    bio: text(input.bio ?? '', 'bio', 500, { multiline: true }),
    tags: tags.map((tag) => text(tag, 'tag', 24, { min: 1 })),
    color: int(input.color ?? DEFAULT_COLOR, 'color', 0xffffff),
    icon: int(input.icon ?? 0, 'icon', 999_999),
  };
  for (const field of ['background', 'backgroundEnd', 'panel', 'text', 'bubble', 'glow', 'nameColor', 'patternColour'] as const) {
    if (input[field] != null) profile[field] = int(input[field], field, 0xffffff);
  }
  // For the plugins of others: they get the status all the same, for the preview and the profile.
  if (bool(input.noBubbleStatus ?? false, 'noBubbleStatus')) profile.noBubbleStatus = true;
  for (const field of ['avatar', 'banner'] as const) {
    if (input[field] != null && input[field] !== '') profile[field] = match(input[field], field, ...PICTURES);
  }
  for (const [picture, field] of [
    ['avatar', 'avatarFrame'],
    ['banner', 'bannerFrame'],
  ] as const) {
    if (profile[picture] && input[field] != null) profile[field] = parseFrame(input[field], field);
  }
  // What is behind the text of the opened bubble. Only the plugin knows which there are.
  if (input.pattern != null && input.pattern !== '') profile.pattern = match(input.pattern, 'pattern', WORD);
  for (const field of ['patternInBubbleColour', 'shortBubble', 'cropBottom'] as const) {
    if (bool(input[field] ?? false, field)) profile[field] = true;
  }
  if (input.fc != null) {
    const { name, crest } = object(input.fc, 'fc');
    profile.fc = { name: text(name, 'fc name', 32, { min: 1 }) };
    if (crest != null && crest !== '') profile.fc.crest = match(crest, 'fc crest', /^[0-9a-f]{16}$/);
  }
  const links = input.links ?? [];
  if (!Array.isArray(links) || links.length > 8) throw new HttpError(400, 'links must be a list of at most 8');
  if (links.length > 0) {
    // friendsOnly: only friends get the link. hiddenFrom: these players don't, friends or not. noButton is for whoever shows the profile.
    profile.links = links.map((link) => ({
      kind: match(object(link, 'link').kind, 'link kind', WORD),
      handle: linkHandle(link.kind, link.handle),
      ...linkName(link.kind, link.name ?? ''),
      ...(bool(link.friendsOnly ?? false, 'link friendsOnly') && { friendsOnly: true }),
      ...hiddenFrom(link.hiddenFrom ?? []),
      ...(bool(link.noButton ?? false, 'link noButton') && { noButton: true }),
    }));
  }
  const friendsOnly = input.friendsOnly ?? [];
  if (!Array.isArray(friendsOnly)) throw new HttpError(400, 'friendsOnly must be a list');
  for (const field of friendsOnly) oneOf(field, 'each of friendsOnly', RESTRICTABLE);
  if (friendsOnly.length > 0) profile.friendsOnly = RESTRICTABLE.filter((field) => friendsOnly.includes(field));
  if (oneOf(input.audience ?? 'everyone', 'audience', ['everyone', 'friends']) === 'friends') profile.audience = 'friends';
  return profile;
}

export const identOf = (name: string, world: number) => createHash('sha256').update(`ident:${name}@${world}`).digest('hex').slice(0, 32);

export function presenceOptions({ invisible = false, job = 0, state = 'online' }: Record<string, unknown>): PresenceOptions {
  return { invisible: bool(invisible, 'invisible'), job: int(job, 'job', 255), state: oneOf(state, 'state', STATES) };
}

export const askersOf = (body: Record<string, unknown>): Askers => oneOf(body.requests ?? 'everyone', 'requests', ASKERS);

export function ownerHash(req: IncomingMessage) {
  const match = TOKEN.exec(req.headers.authorization ?? '');
  if (!match) throw new HttpError(401, 'missing or malformed token');
  return createHash('sha256').update(match[1]).digest('hex');
}

export function requireId(value: unknown, field: string) {
  if (typeof value !== 'string' || !ID.test(value)) throw new HttpError(400, `${field} must be 32 hex characters`);
  return value;
}

// Returns the distinct values, sorted.
export function requireList(value: unknown, field: string, min: number, max: number, pattern: RegExp, rule: string): string[] {
  if (!Array.isArray(value) || value.length < min || value.length > max) {
    throw new HttpError(400, `${field} must be a list of ${min}-${max}`);
  }
  for (const item of value) {
    if (typeof item !== 'string' || !pattern.test(item)) throw new HttpError(400, `each of ${field} must be ${rule}`);
  }
  return [...new Set(value)].sort();
}

// Whom the player blocked, sent along with a profile in case the server has lost it.
export const requireBlocked = (body: unknown) =>
  requireList(object(body, 'profile').blocked ?? [], 'blocked', 0, MAX_BLOCKS, ID, '32 hex characters');
export const requirePrefixes = (value: unknown) => new Set(requireList(value, 'prefixes', 0, MAX_PREFIXES, PREFIX, '4 hex characters'));

// The home worlds a player's game has. Undefined when they didn't say.
export function worldsOf(body: Record<string, unknown>) {
  const { worlds } = body;
  if (worlds === undefined) return undefined;
  if (!Array.isArray(worlds) || worlds.length > MAX_WORLDS) throw new HttpError(400, `worlds must be a list of at most ${MAX_WORLDS}`);
  return new Set(worlds.map((world) => int(world, 'each of worlds', 65_535)));
}
