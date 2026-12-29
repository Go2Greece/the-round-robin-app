/* Seeds rr_products and rr_roles: the two targeting catalogues.
 *
 * A lesson will carry products and roles as arrays of these slugs. Neither field exists on any
 * lesson yet and nothing filters by either; this script only puts the catalogues there, so that
 * the step which adds the fields has something to check a slug against.
 *
 *   mongosh "<connection string>" database/seed-catalogues.js               # dry run
 *   mongosh "<connection string>" --eval "APPLY=true" database/seed-catalogues.js
 *
 * Idempotent. An entry is matched by slug: a missing one is inserted, an existing one is left
 * exactly as it is, including any editing done in the Admin since. Run it twice and the second
 * run reports nothing to do. It reads and writes only rr_products and rr_roles, and never
 * rr_insights or any other collection.
 */

const apply = typeof APPLY !== 'undefined' && APPLY === true;

/* The four products. The Round Robin is first and is what a lesson with no products field means,
 * so it must exist before anything is tagged. Study Guides is here because it is a product the
 * platform recognises, not because its application is being built: it needs a syllabus, progress
 * and certification objectives, and that is a different app over the same lessons. */
const PRODUCTS = [
  { slug: 'the-round-robin',      name: 'The Round Robin',     sortOrder: 10,
    description: 'Application delivery, ADC and load balancing. The original product and what a lesson belongs to when it names no product at all.' },
  { slug: 'application-security', name: 'Application Security', sortOrder: 20,
    description: 'OWASP, API security and application security generally, independent of any one vendor.' },
  { slug: 'the-daily-waf',        name: 'The Daily WAF',        sortOrder: 30,
    description: 'Vendor-specific web application firewall knowledge: policies, signatures, tuning and false positives.' },
  { slug: 'study-guides',         name: 'Study Guides',         sortOrder: 40,
    description: 'Certification preparation against a published blueprint, F5 first. A different application shape over the same lessons.' }
];

/* The four professional roles. A lesson with no roles field is for every role, so this list is
 * what somebody picks from when a lesson is meant for fewer. Where a subject needs a different
 * treatment for a different role, that is a separate lesson carrying that role - never a variant
 * of this one. */
const ROLES = [
  { slug: 'engineer',        name: 'Engineer',        sortOrder: 10,
    description: 'Builds, configures and troubleshoots. Wants the mechanism and the commands.' },
  { slug: 'architect',       name: 'Architect',       sortOrder: 20,
    description: 'Designs the solution. Wants the trade-offs, the failure modes and why one approach beats another.' },
  { slug: 'ciso',            name: 'CISO',            sortOrder: 30,
    description: 'Owns the risk. Wants exposure, impact and what the organisation is committing to.' },
  { slug: 'project-manager', name: 'Project Manager', sortOrder: 40,
    description: 'Owns delivery. Wants dependencies, effort and what has to be true before a change can ship.' }
];

function seed(collectionName, entries, noun) {
  const col = db.getCollection(collectionName);
  let inserted = 0, already = 0;

  print('');
  print(collectionName);

  entries.forEach(function (e) {
    const existing = col.findOne({ slug: e.slug });
    if (existing) {
      already++;
      print('  = ' + e.slug + '  already there, left alone');
      return;
    }

    print('  + ' + e.slug + '  would insert "' + e.name + '"');
    if (apply) {
      col.insertOne({
        slug: e.slug,
        name: e.name,
        sortOrder: e.sortOrder,
        active: true,
        description: e.description,
        updatedAt: new Date()
      });
      inserted++;
    }
  });

  // The API creates this on start-up too. Doing it here means the catalogue is safe to seed
  // before the API has ever run against this database.
  if (apply) {
    col.createIndex({ slug: 1 }, { unique: true, name: collectionName + '_slug_unique' });
  }

  print('  ' + entries.length + ' ' + noun + ': ' + already + ' already there, ' +
        (apply ? inserted + ' inserted' : (entries.length - already) + ' to insert'));
}

seed('rr_products', PRODUCTS, 'products');
seed('rr_roles', ROLES, 'roles');

print('');
if (!apply) {
  print('Dry run. Nothing was written.');
  print('Run again with --eval "APPLY=true" to insert.');
} else {
  print('Done.');
}
