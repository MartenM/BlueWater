import { serverApiClient } from '#lib/server/api/client.ts';
import { currentYearMonth, monthRangeDates, parseYearMonth } from '#lib/agendaMonth.ts';
import type { PageMeta } from '#lib/site.ts';
import type { PageServerLoad } from './$types';

const MONTHS_SHOWN = 2;

const meta: PageMeta = { title: 'Agenda' };

export const load: PageServerLoad = async ({ url, fetch, cookies }) => {
	const yearMonth = parseYearMonth(url.searchParams.get('month')) ?? currentYearMonth();
	const client = serverApiClient(cookies, fetch);
	const { start, end } = monthRangeDates(yearMonth, MONTHS_SHOWN);

	try {
		const items = await client.range(start, end);
		return { meta, yearMonth, items: items.map((item) => ({ ...item })), error: false };
	} catch {
		return { meta, yearMonth, items: [], error: true };
	}
};
