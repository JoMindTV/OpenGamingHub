# Nexus VIIPER Guide 1.0.0

Install this ZIP as a separate WordPress plugin. Keep the existing Nexus Elementor companion active.

Open **Tools → Nexus VIIPER Guide → Publish Guide And Add Links** to create `/drivers/viiper/` using native Elementor containers, headings, text editors and a button. This action also adds a Drivers-page link and contextual links on existing published Elementor pages/templates mentioning VIIPER. Activation alone does not change published content.

The page distinguishes the public hbashton-based beta from the Alia5 migration preview. It does not announce an untested stable release. Existing guide pages are preserved rather than overwritten. Existing page layouts, other text, SEO metadata and advertising settings are retained. The new guide receives its own Rank Math title and description.

Contextual-link backups support **Undo Contextual Link Changes**. Undo skips a document if it has been edited since the link update. The guide itself stays available and can be edited or moved to draft in Pages. Take a current site backup before any production content update.

After publishing, clear Elementor generated files and page/CDN caches, then check desktop/mobile layout and the links. PHP syntax and native Elementor JSON were checked locally; WordPress/Elementor Pro rendering and production behavior still require staging review.

Maintained by EmuCores. GPL-3.0-or-later.
