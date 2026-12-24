// The Round Robin: sample data for the rr_ collections.
// Run at the mongosh prompt, in the database that holds the rr_ collections:
//   load("C:/Users/Graham/source/repos/the-round-robin-app/database/seed.js")
// Safe to run more than once: each document is matched on its slug and replaced, never duplicated.
// It writes only to rr_vendors, rr_insights and rr_alerts.

var now = new Date();
function put(coll, doc) {
  doc.updatedAt = now;
  db.getCollection(coll).replaceOne({ slug: doc.slug }, doc, { upsert: true });
}

// ---- vendors ----
put("rr_vendors", {
  "slug": "f5",
  "name": "F5",
  "label": "F5 BIG-IP",
  "sortOrder": 1,
  "active": true
});
put("rr_vendors", {
  "slug": "netscaler",
  "name": "NetScaler",
  "label": "NetScaler",
  "sortOrder": 2,
  "active": true
});
put("rr_vendors", {
  "slug": "cloudflare",
  "name": "Cloudflare",
  "label": "Cloudflare",
  "sortOrder": 3,
  "active": true
});
put("rr_vendors", {
  "slug": "aws",
  "name": "AWS",
  "label": "AWS",
  "sortOrder": 4,
  "active": true
});
put("rr_vendors", {
  "slug": "azure",
  "name": "Microsoft Azure",
  "label": "Microsoft Azure",
  "sortOrder": 5,
  "active": true
});
put("rr_vendors", {
  "slug": "imperva",
  "name": "Imperva",
  "label": "Imperva",
  "sortOrder": 6,
  "active": true
});

// ---- insights ----
put("rr_insights", {
  "slug": "f5-oneconnect",
  "vendor": "f5",
  "vendorLabel": "F5 BIG-IP",
  "product": "LTM",
  "title": "Understanding OneConnect",
  "publishDate": new Date("2026-12-24T00:00:00Z"),
  "durationSeconds": 80,
  "durationLabel": "90 sec",
  "status": "published",
  "minAppVersion": 1,
  "template": "connection-flow",
  "content": {
    "duration": 80,
    "labels": {
      "client": "CLIENT SIDE",
      "server": "SERVER SIDE",
      "showAt": 9.5
    },
    "clients": [
      {
        "id": "a",
        "name": "Client A",
        "address": "10.1.1.11",
        "appearAt": 0.5,
        "link": {
          "startAt": 10,
          "upAt": 13
        },
        "active": [
          10,
          25
        ]
      },
      {
        "id": "b",
        "name": "Client B",
        "address": "10.1.1.12",
        "appearAt": 2,
        "link": {
          "startAt": 40,
          "upAt": 43
        },
        "active": [
          40,
          55
        ]
      },
      {
        "id": "c",
        "name": "Client C",
        "address": "10.1.1.13",
        "appearAt": 3.5,
        "link": {
          "startAt": 55,
          "upAt": 58
        },
        "active": [
          55,
          70
        ]
      }
    ],
    "proxy": {
      "name": "BIG-IP",
      "listener": "vs_web :443",
      "profile": "+ oneconnect",
      "appearAt": 5.5,
      "processing": [
        [
          45.5,
          47
        ],
        [
          60.5,
          62
        ]
      ],
      "profileHighlight": [
        [
          25,
          40
        ]
      ],
      "idleFrom": 22
    },
    "server": {
      "name": "Pool member",
      "address": "10.2.0.21:80",
      "appearAt": 7.5,
      "link": {
        "startAt": 15,
        "upAt": 18
      },
      "inUse": [
        [
          18,
          22
        ],
        [
          47,
          51.5
        ],
        [
          62,
          66.5
        ]
      ],
      "highlight": [
        [
          25,
          40
        ]
      ],
      "noteFrom": 25,
      "noteIdle": "Kept open, idle",
      "noteBusy": "In use"
    },
    "packets": [
      {
        "start": 10,
        "end": 11,
        "link": "a",
        "dir": "in",
        "label": "SYN"
      },
      {
        "start": 11,
        "end": 12,
        "link": "a",
        "dir": "out",
        "label": "SYN-ACK"
      },
      {
        "start": 12,
        "end": 13,
        "link": "a",
        "dir": "in",
        "label": "ACK"
      },
      {
        "start": 13,
        "end": 15,
        "link": "a",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 15,
        "end": 16,
        "link": "server",
        "dir": "in",
        "label": "SYN"
      },
      {
        "start": 16,
        "end": 17,
        "link": "server",
        "dir": "out",
        "label": "SYN-ACK"
      },
      {
        "start": 17,
        "end": 18,
        "link": "server",
        "dir": "in",
        "label": "ACK"
      },
      {
        "start": 18,
        "end": 20,
        "link": "server",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 20,
        "end": 22,
        "link": "server",
        "dir": "out",
        "label": "200 OK"
      },
      {
        "start": 22,
        "end": 24.5,
        "link": "a",
        "dir": "out",
        "label": "200 OK"
      },
      {
        "start": 40,
        "end": 41,
        "link": "b",
        "dir": "in",
        "label": "SYN"
      },
      {
        "start": 41,
        "end": 42,
        "link": "b",
        "dir": "out",
        "label": "SYN-ACK"
      },
      {
        "start": 42,
        "end": 43,
        "link": "b",
        "dir": "in",
        "label": "ACK"
      },
      {
        "start": 43,
        "end": 45.5,
        "link": "b",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 47,
        "end": 49,
        "link": "server",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 49,
        "end": 51.5,
        "link": "server",
        "dir": "out",
        "label": "200 OK"
      },
      {
        "start": 51.5,
        "end": 54,
        "link": "b",
        "dir": "out",
        "label": "200 OK"
      },
      {
        "start": 55,
        "end": 56,
        "link": "c",
        "dir": "in",
        "label": "SYN"
      },
      {
        "start": 56,
        "end": 57,
        "link": "c",
        "dir": "out",
        "label": "SYN-ACK"
      },
      {
        "start": 57,
        "end": 58,
        "link": "c",
        "dir": "in",
        "label": "ACK"
      },
      {
        "start": 58,
        "end": 60.5,
        "link": "c",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 62,
        "end": 64,
        "link": "server",
        "dir": "in",
        "label": "GET /"
      },
      {
        "start": 64,
        "end": 66.5,
        "link": "server",
        "dir": "out",
        "label": "200 OK"
      },
      {
        "start": 66.5,
        "end": 69,
        "link": "c",
        "dir": "out",
        "label": "200 OK"
      }
    ],
    "captions": [
      {
        "at": 0,
        "text": "Three clients need the same application."
      },
      {
        "at": 5,
        "text": "BIG-IP is the virtual server in front. Behind it sits one pool member."
      },
      {
        "at": 10,
        "text": "Client A opens a TCP connection to the virtual server."
      },
      {
        "at": 13,
        "text": "Client A sends its HTTP request."
      },
      {
        "at": 15,
        "text": "BIG-IP opens a server-side TCP connection to the pool member."
      },
      {
        "at": 18,
        "text": "BIG-IP forwards the request and the pool member responds."
      },
      {
        "at": 22,
        "text": "BIG-IP returns the response to Client A."
      },
      {
        "at": 25,
        "text": "The transaction is complete. BIG-IP keeps the server-side connection open."
      },
      {
        "at": 32,
        "text": "The idle connection waits in the reuse pool for the next request."
      },
      {
        "at": 40,
        "text": "Client B opens its own client-side TCP connection."
      },
      {
        "at": 43,
        "text": "Client B sends its HTTP request."
      },
      {
        "at": 45.5,
        "text": "No new handshake. BIG-IP takes the idle server-side connection."
      },
      {
        "at": 47,
        "text": "Client B’s request travels over the reused connection."
      },
      {
        "at": 51.5,
        "text": "BIG-IP returns the response to Client B."
      },
      {
        "at": 54,
        "text": "The server-side connection goes back to the reuse pool."
      },
      {
        "at": 55,
        "text": "Client C opens its own client-side TCP connection."
      },
      {
        "at": 58,
        "text": "Client C sends its HTTP request."
      },
      {
        "at": 60.5,
        "text": "Again no new handshake. The same server-side connection is reused."
      },
      {
        "at": 62,
        "text": "Client C’s request travels over the reused connection."
      },
      {
        "at": 66.5,
        "text": "BIG-IP returns the response to Client C."
      },
      {
        "at": 69,
        "text": "The server-side connection goes back to the reuse pool."
      },
      {
        "at": 70,
        "text": "Three independent client-side connections."
      },
      {
        "at": 73.5,
        "text": "One server-side connection carried all three requests."
      },
      {
        "at": 77,
        "text": "One server-side TCP handshake instead of three."
      }
    ],
    "parts": [
      0,
      10,
      25,
      40,
      55,
      70
    ],
    "summary": {
      "clientsFrom": 70,
      "clientsTo": 73.5,
      "serverFrom": 73.5
    }
  },
  "body": [
    "OneConnect keeps idle server-side TCP connections open and reuses them for requests from other clients. The pool member handles fewer handshakes and far fewer concurrent connections.",
    "The source prefix mask decides who may share. At `0.0.0.0` any client can reuse any idle connection. Without SNAT the server sees the first client's address, so insert X-Forwarded-For."
  ],
  "further": {
    "label": "K7208, Overview of the OneConnect profile",
    "url": "https://my.f5.com/manage/s/article/K7208"
  }
});

put("rr_insights", {
  "slug": "f5-vs-precedence",
  "vendor": "f5",
  "vendorLabel": "F5 BIG-IP",
  "product": "LTM",
  "title": "Virtual server precedence: destination, source, port",
  "publishDate": new Date("2026-12-21T00:00:00Z"),
  "durationSeconds": 40,
  "durationLabel": "60 sec",
  "status": "published",
  "minAppVersion": 1,
  "template": "worked-table",
  "content": {
    "duration": 40,
    "exampleLabel": "INCOMING CONNECTION",
    "example": [
      {
        "label": "DESTINATION",
        "value": "192.0.2.10"
      },
      {
        "label": "SOURCE",
        "value": "10.1.1.12"
      },
      {
        "label": "PORT",
        "value": "443"
      }
    ],
    "tableLabel": "VIRTUAL SERVERS, COMPARED LEFT TO RIGHT",
    "columnWidths": ["1.13fr", "1fr", "44px"],
    "columns": [
      "DESTINATION",
      "SOURCE",
      "PORT"
    ],
    "rows": [
      {
        "name": "vs_a",
        "cells": [
          "192.0.2.0/24",
          "10.1.1.12/32",
          "443"
        ],
        "outAt": 1
      },
      {
        "name": "vs_b",
        "cells": [
          "192.0.2.10/32",
          "0.0.0.0/0",
          "*"
        ],
        "outAt": 2
      },
      {
        "name": "vs_c",
        "cells": [
          "192.0.2.10/32",
          "10.1.1.0/24",
          "*"
        ],
        "outAt": 3
      },
      {
        "name": "vs_d",
        "cells": [
          "192.0.2.10/32",
          "10.1.1.0/24",
          "443"
        ],
        "outAt": null
      }
    ],
    "steps": [
      {
        "at": 0,
        "caption": "Four virtual servers could take this connection. BIG-IP compares them left to right."
      },
      {
        "at": 8,
        "caption": "Destination. vs_a only matches a /24, so it drops out."
      },
      {
        "at": 18,
        "caption": "Source. vs_b accepts any source, so the two /24 matches stay."
      },
      {
        "at": 28,
        "caption": "Port. vs_c and vs_d tie so far. vs_d names port 443, so it takes the connection."
      }
    ]
  },
  "body": [
    "BIG-IP gives each new connection to one virtual server. It compares destination address first, then source address, then service port. At every step the most specific match stays and the rest drop out.",
    "Order beats detail. vs_a has an exact source and port, yet it loses at step 1: its destination is a /24."
  ],
  "further": {
    "label": "K14800, virtual server matching order",
    "url": "https://my.f5.com/manage/s/article/K14800"
  }
});

// Added for the first live test. Technical wording is a first draft and needs the author's review.
put("rr_insights", {
  "slug": "f5-snat-automap",
  "vendor": "f5",
  "vendorLabel": "F5 BIG-IP",
  "product": "LTM",
  "title": "SNAT Auto Map: which address does the server see?",
  "publishDate": new Date("2026-12-23T00:00:00Z"),
  "durationSeconds": 30,
  "durationLabel": "30 sec",
  "status": "published",
  "minAppVersion": 2,
  "template": "worked-table",
  "content": {
    "duration": 30,
    "exampleLabel": "CONNECTION LEAVING BIG-IP",
    "example": [
      {
        "label": "CLIENT",
        "value": "10.1.1.12"
      },
      {
        "label": "POOL MEMBER",
        "value": "10.2.0.21"
      },
      {
        "label": "EGRESS VLAN",
        "value": "internal"
      }
    ],
    "tableLabel": "SELF IP ADDRESSES ON THIS BIG-IP",
    "nameWidth": "74px",
    "winLabel": "USED",
    "columns": [
      "FLOATING",
      "VLAN"
    ],
    "rows": [
      {
        "name": "10.2.0.2",
        "cells": [
          "no",
          "internal"
        ],
        "outAt": 1
      },
      {
        "name": "10.3.0.2",
        "cells": [
          "no",
          "dmz"
        ],
        "outAt": 1
      },
      {
        "name": "10.3.0.5",
        "cells": [
          "yes",
          "dmz"
        ],
        "outAt": 2
      },
      {
        "name": "10.2.0.5",
        "cells": [
          "yes",
          "internal"
        ],
        "outAt": null
      }
    ],
    "steps": [
      {
        "at": 0,
        "caption": "Auto Map must pick one of BIG-IP's own self IP addresses as the new source address."
      },
      {
        "at": 9,
        "caption": "Floating first. A floating address moves at failover, so the two fixed ones drop out."
      },
      {
        "at": 19,
        "caption": "Then the egress VLAN. 10.3.0.5 floats but sits on another VLAN, so 10.2.0.5 is used."
      }
    ]
  },
  "body": [
    "With SNAT Auto Map the pool member sees a BIG-IP self IP address as the source, not the client. The reply comes back to BIG-IP without the server needing a route to the client.",
    "BIG-IP prefers a floating self IP on the egress VLAN, then a floating one on another VLAN, then non-floating addresses. Give every VLAN that carries SNAT traffic a floating self IP, or BIG-IP can pick an address from a different VLAN and replies may go astray."
  ],
  "further": {
    "label": "K7336, SNAT Automap and self IP address selection",
    "url": "https://my.f5.com/manage/s/article/K7336"
  }
});

put("rr_insights", {
  "slug": "f5-least-connections",
  "vendor": "f5",
  "vendorLabel": "F5 BIG-IP",
  "product": "LTM",
  "title": "Least Connections: who gets the next request?",
  "publishDate": new Date("2026-12-22T00:00:00Z"),
  "durationSeconds": 30,
  "durationLabel": "30 sec",
  "status": "published",
  "minAppVersion": 2,
  "template": "worked-table",
  "content": {
    "duration": 30,
    "exampleLabel": "NEW CONNECTION",
    "example": [
      {
        "label": "REQUEST",
        "value": "GET /"
      },
      {
        "label": "POOL",
        "value": "pool_web"
      },
      {
        "label": "METHOD",
        "value": "Least Conn"
      }
    ],
    "tableLabel": "POOL MEMBERS",
    "nameWidth": "74px",
    "winLabel": "CHOSEN",
    "columns": [
      "MONITOR",
      "CONNECTIONS"
    ],
    "rows": [
      {
        "name": "10.2.0.21",
        "cells": [
          "down",
          "0"
        ],
        "outAt": 1
      },
      {
        "name": "10.2.0.22",
        "cells": [
          "up",
          "41"
        ],
        "outAt": 2
      },
      {
        "name": "10.2.0.23",
        "cells": [
          "up",
          "12"
        ],
        "outAt": null
      },
      {
        "name": "10.2.0.24",
        "cells": [
          "up",
          "27"
        ],
        "outAt": 2
      }
    ],
    "steps": [
      {
        "at": 0,
        "caption": "Four pool members. BIG-IP must choose one for this new connection."
      },
      {
        "at": 9,
        "caption": "Availability first. A member its monitor has marked down is never chosen, even with zero connections."
      },
      {
        "at": 19,
        "caption": "Then the count. Of the members that are up, the one with the fewest current connections is chosen."
      }
    ]
  },
  "body": [
    "Least Connections (member) sends each new connection to the available pool member with the fewest current connections in that pool. It suits pools of similar servers where connections last for different lengths of time.",
    "The node variant counts a server's connections across every pool it belongs to. Use it when the same server sits in several pools."
  ],
  "further": null
});

// ---- alerts ----
put("rr_alerts", {
  "slug": "sample-a1",
  "type": "security",
  "severity": "CRITICAL",
  "organisation": "F5 BIG-IP",
  "title": "Critical vulnerability disclosed in BIG-IP",
  "summary": "Vendor advisory identifies a vulnerability requiring immediate assessment of affected deployments.",
  "publishedAt": new Date("2026-12-24T09:42:00Z"),
  "status": "published",
  "detail": {
    "published": "Thu 24 Dec 2026, 09:42",
    "facts": [
      {
        "label": "CVE identifier",
        "value": "[CVE-YYYY-NNNNN]",
        "mono": true
      },
      {
        "label": "Affected products",
        "value": "BIG-IP [AFFECTED MODULES AND VERSIONS]"
      }
    ],
    "sections": [
      {
        "title": "Summary",
        "text": "Vendor advisory identifies a vulnerability requiring immediate assessment of affected deployments. [VULNERABILITY DESCRIPTION]"
      },
      {
        "title": "Technical and operational implications",
        "text": "Devices running affected versions may be exposed until they are updated or mitigated. Exposure depends on whether the affected component is reachable from untrusted networks."
      },
      {
        "title": "Recommended actions",
        "steps": [
          "Identify devices running affected versions.",
          "Apply the fixed release or the mitigation in the advisory.",
          "Review logs for the indicators the advisory describes."
        ]
      }
    ],
    "sources": [
      "F5 security advisory [ARTICLE NUMBER]",
      "CVE record [CVE-YYYY-NNNNN]"
    ]
  }
});

put("rr_alerts", {
  "slug": "sample-a2",
  "type": "news",
  "severity": null,
  "organisation": "HMRC",
  "title": "Major cybersecurity incident publicly disclosed",
  "summary": "Authorities publish initial information about a cybersecurity incident affecting a government organisation.",
  "publishedAt": new Date("2026-12-24T08:15:00Z"),
  "status": "published",
  "detail": {
    "published": "Thu 24 Dec 2026, 08:15",
    "facts": [
      {
        "label": "Organisation affected",
        "value": "HMRC"
      },
      {
        "label": "Status",
        "value": "Publicly disclosed, investigation ongoing"
      }
    ],
    "sections": [
      {
        "title": "Summary",
        "text": "Authorities publish initial information about a cybersecurity incident affecting a government organisation. [INCIDENT DETAILS]"
      },
      {
        "title": "Technical and operational implications",
        "text": "The cause has not been published and no vendor product has been named. There is no action for the technologies you follow unless a vendor advisory is issued. A security alert will follow if one is."
      }
    ],
    "sources": [
      "Official statement [SOURCE]",
      "National cyber security authority notice [SOURCE]"
    ]
  }
});

put("rr_alerts", {
  "slug": "sample-a3",
  "type": "security",
  "severity": "HIGH",
  "organisation": "NETSCALER",
  "title": "Security advisory published for NetScaler Gateway",
  "summary": "Administrators advised to review affected software versions and available updates.",
  "publishedAt": new Date("2026-12-23T16:30:00Z"),
  "status": "published",
  "detail": null
});

put("rr_alerts", {
  "slug": "sample-a4",
  "type": "news",
  "severity": null,
  "organisation": "EUROPEAN RETAILER",
  "title": "Customer data breach publicly confirmed",
  "summary": "Company statement confirms unauthorised access to customer records and an ongoing investigation.",
  "publishedAt": new Date("2026-12-23T11:05:00Z"),
  "status": "published",
  "detail": null
});

put("rr_alerts", {
  "slug": "sample-a5",
  "type": "security",
  "severity": "MEDIUM",
  "organisation": "CLOUDFLARE",
  "title": "Security advisory published for managed WAF rules",
  "summary": "Advisory describes a rule bypass under specific configurations. Review recommended.",
  "publishedAt": new Date("2026-12-21T14:20:00Z"),
  "status": "published",
  "detail": null
});

put("rr_alerts", {
  "slug": "sample-a6",
  "type": "news",
  "severity": null,
  "organisation": "TELECOMS OPERATOR",
  "title": "Service disruption attributed to cyberattack",
  "summary": "Operator confirms a network intrusion and outlines the services affected.",
  "publishedAt": new Date("2026-12-21T07:50:00Z"),
  "status": "published",
  "detail": null
});

print("rr_vendors:  " + db.rr_vendors.countDocuments({}));
print("rr_insights: " + db.rr_insights.countDocuments({}));
print("rr_alerts:   " + db.rr_alerts.countDocuments({}));
