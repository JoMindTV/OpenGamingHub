<?php
/**
 * Plugin Name: Nexus VIIPER Guide
 * Description: Adds an editable VIIPER guide and contextual links to existing Nexus Elementor content.
 * Version: 1.0.0
 * Author: EmuCores
 * License: GPL-3.0-or-later
 */
if (!defined('ABSPATH')) exit;

final class Nexus_Viiper_Guide {
    const BACKUPS = 'nexus_viiper_guide_link_backups_v1';
    public static function boot() {
        add_action('admin_menu', function () { add_management_page('VIIPER Guide', 'Nexus VIIPER Guide', 'manage_options', 'nexus-viiper-guide', [__CLASS__, 'screen']); });
        add_action('admin_post_nexus_viiper_guide', [__CLASS__, 'apply']);
    }
    public static function screen() {
        if (!current_user_can('manage_options')) return;
        echo '<div class="wrap"><h1>VIIPER Guide</h1><p>Publish an editable guide at <code>/drivers/viiper/</code>, add a link on the Drivers page, and link existing VIIPER mentions in Elementor text and headings. Your other page content and advertising settings are preserved.</p>';
        if (isset($_GET['updated'])) echo '<div class="notice notice-success"><p>VIIPER guide and contextual links updated.</p></div>';
        echo '<p>The guide distinguishes the existing public beta from the Alia5 migration preview. It does not announce a stable Nexus release.</p><form method="post" action="'.esc_url(admin_url('admin-post.php')).'"><input type="hidden" name="action" value="nexus_viiper_guide">';
        wp_nonce_field('nexus_viiper_guide');
        echo '<button class="button button-primary" name="operation" value="publish">Publish Guide And Add Links</button> <button class="button" name="operation" value="undo">Undo Contextual Link Changes</button></form><p>Existing guide pages edited outside this plugin are preserved. Review the page on desktop and mobile after publishing.</p></div>';
    }
    private static function template() {
        $data = json_decode(file_get_contents(__DIR__.'/viiper.json'), true);
        if (!is_array($data) || empty($data['content'])) throw new Exception('Guide template is unavailable.');
        return $data;
    }
    private static function link_text($html, $url) {
        $parts = preg_split('/(<[^>]+>)/u', $html, -1, PREG_SPLIT_DELIM_CAPTURE);
        $anchor = 0; $skip = 0;
        foreach ($parts as &$part) {
            if (substr($part, 0, 1) === '<') {
                if (preg_match('/^<a\b/i', $part)) $anchor++;
                if (preg_match('/^<\/a\s*>/i', $part)) $anchor = max(0, $anchor - 1);
                if (preg_match('/^<(script|style)\b/i', $part)) $skip++;
                if (preg_match('/^<\/(script|style)\s*>/i', $part)) $skip = max(0, $skip - 1);
            } elseif (!$anchor && !$skip) {
                $part = preg_replace('/\bVIIPER\b/iu', '<a href="'.esc_url($url).'">VIIPER</a>', $part);
            }
        }
        unset($part);
        return implode('', $parts);
    }
    private static function walk(&$nodes, $url) {
        foreach ($nodes as &$node) {
            $kind = $node['widgetType'] ?? '';
            if ($kind === 'text-editor' && isset($node['settings']['editor'])) {
                $node['settings']['editor'] = self::link_text($node['settings']['editor'], $url);
            }
            if ($kind === 'heading' && preg_match('/\bVIIPER\b/iu', strip_tags($node['settings']['title'] ?? '')) && empty($node['settings']['link']['url'])) {
                $node['settings']['link'] = ['url' => $url];
            }
            if (!empty($node['elements']) && is_array($node['elements'])) self::walk($node['elements'], $url);
        }
        unset($node);
    }
    private static function undo() {
        $backups = get_option(self::BACKUPS, []);
        foreach ($backups as $id => $old) {
            $data = get_post_meta($id, '_elementor_data', true);
            $post = get_post($id);
            if (!$post) continue;
            if (hash('sha256', $data."\n".$post->post_content) !== $old['updated_hash']) continue;
            wp_update_post(['ID' => (int)$id, 'post_content' => wp_slash($old['content'])]);
            if ($old['data'] !== '') update_post_meta($id, '_elementor_data', wp_slash($old['data']));
            else delete_post_meta($id, '_elementor_data');
            delete_post_meta($id, '_elementor_css');
            unset($backups[$id]);
        }
        update_option(self::BACKUPS, $backups, false);
    }
    public static function apply() {
        if (!current_user_can('manage_options')) wp_die('Administrator access required.');
        check_admin_referer('nexus_viiper_guide');
        try {
            if (($_POST['operation'] ?? '') === 'undo') {
                self::undo();
            } else {
                if (!did_action('elementor/loaded')) throw new Exception('Activate Elementor before creating the guide.');
                $parent = get_page_by_path('drivers');
                if (!$parent) throw new Exception('The Drivers page could not be found.');
                $guide = get_page_by_path('drivers/viiper');
                $tpl = self::template();
                if (!$guide) {
                    $id = wp_insert_post(['post_type' => 'page', 'post_title' => $tpl['title'], 'post_name' => 'viiper', 'post_parent' => $parent->ID, 'post_status' => 'publish'], true);
                    if (is_wp_error($id)) throw new Exception($id->get_error_message());
                    update_post_meta($id, '_elementor_edit_mode', 'builder');
                    update_post_meta($id, '_elementor_template_type', 'wp-page');
                    update_post_meta($id, '_wp_page_template', 'elementor_header_footer');
                    update_post_meta($id, '_elementor_page_settings', $tpl['page_settings']);
                    update_post_meta($id, '_elementor_data', wp_slash(wp_json_encode($tpl['content'])));
                    update_post_meta($id, 'rank_math_title', 'VIIPER Driver & Virtual Controller Setup | DS4Windows Nexus');
                    update_post_meta($id, 'rank_math_description', 'Learn what Alia5 VIIPER does, download the official Windows release, understand USBIP requirements and compare Nexus beta and migration preview support.');
                    update_post_meta($id, '_nexus_viiper_guide', '1');
                    $guide = get_post($id);
                }
                if ($guide->post_status !== 'publish') throw new Exception('An existing VIIPER guide is not published. Review and publish it before adding links.');
                $url = get_permalink($guide->ID);
                $backups = get_option(self::BACKUPS, []);
                $ids = get_posts(['post_type' => ['page', 'elementor_library'], 'post_status' => 'publish', 'numberposts' => -1, 'fields' => 'ids']);
                foreach ($ids as $id) {
                    if ((int)$id === (int)$guide->ID) continue;
                    $post = get_post($id); $old = get_post_meta($id, '_elementor_data', true);
                    $nodes = json_decode($old, true); $original_nodes = $nodes;
                    $content = $post->post_content;
                    if (is_array($nodes)) {
                        self::walk($nodes, $url);
                        if ((int)$id === (int)$parent->ID && strpos($old, 'nx-viiper-related') === false) {
                            $nodes[] = ['id' => 'e91a001', 'elType' => 'container', 'isInner' => false, 'settings' => ['css_classes' => 'nx-box wrap nx-viiper-related', 'content_width' => 'full'], 'elements' => [[
                                'id' => 'e91a002', 'elType' => 'widget', 'widgetType' => 'text-editor', 'settings' => ['_css_classes' => 'nx-leaf', 'editor' => '<h2>VIIPER Driver</h2><p>Understand the virtual controller backend, official downloads and Nexus version compatibility. <a href="'.esc_url($url).'">Read The VIIPER Guide →</a></p>'], 'elements' => []]]];
                        }
                        $updated = ($nodes === $original_nodes) ? $old : wp_json_encode($nodes);
                    } else {
                        $updated = $old;
                        $content = self::link_text($content, $url);
                        if ((int)$id === (int)$parent->ID && strpos($content, $url) === false) $content .= '<p><a href="'.esc_url($url).'">VIIPER Driver And Setup Guide</a></p>';
                    }
                    if ($updated === $old && $content === $post->post_content) continue;
                    wp_save_post_revision($id);
                    if (!isset($backups[$id])) $backups[$id] = ['data' => $old, 'content' => $post->post_content];
                    if (is_array($nodes)) update_post_meta($id, '_elementor_data', wp_slash($updated));
                    if ($content !== $post->post_content) wp_update_post(['ID' => $id, 'post_content' => wp_slash($content)]);
                    $backups[$id]['updated_hash'] = hash('sha256', $updated."\n".$content);
                    delete_post_meta($id, '_elementor_css');
                }
                update_option(self::BACKUPS, $backups, false);
                if (isset(\Elementor\Plugin::$instance->files_manager)) \Elementor\Plugin::$instance->files_manager->clear_cache();
            }
            wp_safe_redirect(admin_url('tools.php?page=nexus-viiper-guide&updated=1')); exit;
        } catch (Throwable $e) { wp_die(esc_html($e->getMessage())); }
    }
}
Nexus_Viiper_Guide::boot();
