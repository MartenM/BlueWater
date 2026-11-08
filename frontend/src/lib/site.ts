// Per-deployment site identity, used for the <title> and social-share (Open Graph / Twitter) meta tags.
// Hardcoded for now, like `footer.ts` and `featured.ts`.
export const site = {
	name: 'A.G.S.R. Gyas',
	description:
		'Roeivereniging A.G.S.R. Gyas in Groningen: nieuws, agenda, foto’s en informatie over roeien bij Gyas.',
	// Social platforms don't render SVG previews, so this is a 1200×630 PNG of the logo.
	image: '/images/og-image.png',
	locale: 'nl_NL'
};

/** Per-page overrides for the share meta tags; return as `meta` from a page's load function. */
export interface PageMeta {
	title?: string;
	description?: string;
	/** Absolute URL, or a path relative to the site origin. */
	image?: string;
	type?: 'website' | 'article';
}

const MAX_DESCRIPTION = 200;

/** Collapses whitespace and truncates to a length that share previews show in full. */
export function metaDescription(text: string | undefined | null): string | undefined {
	const clean = text?.replace(/\s+/g, ' ').trim();
	if (!clean) return undefined;
	return clean.length <= MAX_DESCRIPTION
		? clean
		: clean.slice(0, MAX_DESCRIPTION - 1).trimEnd() + '…';
}
