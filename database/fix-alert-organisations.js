/* Corrects the organisation and targeting on the six sample alerts in rr_alerts.
 *
 * Two faults are being fixed. The organisation held a product ("F5 BIG-IP") or shouting
 * ("NETSCALER", "CLOUDFLARE") where the vendor's own name belongs. And not one alert carried
 * allVendors or vendors at all, so targeting was never expressed: every alert reached everybody,
 * whatever its organisation said.
 *
 * Nobody's feed changes. The three vendor alerts become explicit about naming one vendor, and the
 * three news alerts become explicit about being global, which is what all six were already doing.
 *
 *   mongosh "<connection string>" database/fix-alert-organisations.js              # dry run
 *   mongosh "<connection string>" --eval "APPLY=true" database/fix-alert-organisations.js
 *
 * Only rr_alerts is read or written, and only the six documents named below, and only while they
 * still hold the wrong value: run it twice and the second run reports nothing left to do.
 */

const apply = typeof APPLY !== 'undefined' && APPLY === true;

// slug, the organisation as it is now, and what it should be.
//
// The three news alerts keep their organisation. HMRC, a European retailer and a telecoms operator
// are the subject of the story, not a vendor anybody subscribes to, and replacing that with
// "All vendors" would empty the chip the app shows without putting anything in its place. Their
// targeting is still made explicit. What the app ought to display for a global alert is an open
// question, and this script does not answer it.
const fixes = [
    { slug: 'sample-a1', was: 'F5 BIG-IP',         organisation: 'F5',         vendors: ['f5'] },
    { slug: 'sample-a3', was: 'NETSCALER',         organisation: 'NetScaler',  vendors: ['netscaler'] },
    { slug: 'sample-a5', was: 'CLOUDFLARE',        organisation: 'Cloudflare', vendors: ['cloudflare'] },
    { slug: 'sample-a2', was: 'HMRC',              organisation: null,         vendors: [] },
    { slug: 'sample-a4', was: 'EUROPEAN RETAILER', organisation: null,         vendors: [] },
    { slug: 'sample-a6', was: 'TELECOMS OPERATOR', organisation: null,         vendors: [] }
];

print(apply ? '\nAPPLYING\n' : '\nDRY RUN — nothing is written. Add --eval "APPLY=true" to apply.\n');

let changed = 0, skipped = 0, missing = 0;

for (const fix of fixes) {
    const doc = db.rr_alerts.findOne({ slug: fix.slug });

    if (!doc) {
        print(`  ${fix.slug}  not found, skipping`);
        missing++;
        continue;
    }

    const global = fix.vendors.length === 0;
    const set = { allVendors: global, vendors: fix.vendors };
    if (fix.organisation !== null) set.organisation = fix.organisation;

    // Already correct? Then leave it alone and say so, so a second run is a no-op.
    const organisationDone = fix.organisation === null || doc.organisation === fix.organisation;
    const targetingDone =
        doc.allVendors === global &&
        Array.isArray(doc.vendors) &&
        doc.vendors.length === fix.vendors.length &&
        fix.vendors.every(v => doc.vendors.includes(v));

    if (organisationDone && targetingDone) {
        print(`  ${fix.slug}  already correct`);
        skipped++;
        continue;
    }

    const org = fix.organisation === null
        ? `organisation "${doc.organisation}" kept`
        : `organisation "${doc.organisation}" -> "${fix.organisation}"`;
    const audience = global ? 'all vendors' : fix.vendors.join(', ');

    print(`  ${fix.slug}  ${org}; audience -> ${audience}`);

    if (apply) {
        db.rr_alerts.updateOne({ slug: fix.slug }, { $set: set });
        changed++;
    }
}

print('');
if (apply) {
    print(`  ${changed} updated, ${skipped} already correct, ${missing} not found.`);
} else {
    print(`  ${fixes.length - skipped - missing} would change, ${skipped} already correct, ${missing} not found.`);
}
print('');
