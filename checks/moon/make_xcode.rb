require 'xcodeproj'
path = File.expand_path(__dir__)
project = Xcodeproj::Project.new(File.join(path,'TouchQA.xcodeproj'))
target=project.new_target(:ui_test_bundle,'TouchQA',:ios,'17.0')
file=project.main_group.new_file('DevicePlaytest.swift')
target.source_build_phase.add_file_reference(file)
target.build_configurations.each do |c|
 c.build_settings['PRODUCT_BUNDLE_IDENTIFIER']='studio.gecme.playtest'
 c.build_settings['GENERATE_INFOPLIST_FILE']='YES'
 c.build_settings['SWIFT_VERSION']='5.0'
 c.build_settings['TARGETED_DEVICE_FAMILY']='1,2'
 c.build_settings['CODE_SIGN_STYLE']='Automatic'
end
project.save
scheme=Xcodeproj::XCScheme.new
scheme.add_build_target(target)
scheme.add_test_target(target)
scheme.save_as(project.path,'TouchQA',true)
